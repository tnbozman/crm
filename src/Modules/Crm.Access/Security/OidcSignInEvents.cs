using System.Security.Claims;
using Crm.Access.Services;
using Crm.Access.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crm.Access.Security;

/// <summary>
/// Turns a validated ID token into the CRM session (ADR-004): the external sign-in service finds or creates the user by
/// issuer + subject, and the session principal carries the CRM user ID, display name, mapped roles, provider and security
/// stamp only. Token claims, tokens and email addresses never reach the cookie.
/// </summary>
/// <remarks>
/// The handler creates its events on every request, before authentication, to see whether the request is its callback.
/// So the sign-in service is resolved only when a token arrives: resolving it here would fix the request's ICurrentUser
/// as anonymous before the session is read.
/// </remarks>
internal sealed class OidcSignInEvents(
    IOptions<IdentityOptions> identity,
    ILogger<OidcSignInEvents> logger) : OpenIdConnectEvents
{
    public const string FailedSignInRedirect = "/?signInError=";
    private const string ProtocolError = "protocol_error";
    private const string GenericFailure = "sign_in_failed";

    private static readonly HashSet<string> ShownReasons =
        [ExternalSignInResult.UnknownIssuer, ExternalSignInResult.UserDisabled, ExternalSignInResult.MissingSubject];

    public override async Task TokenValidated(TokenValidatedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var token = context.Principal ?? new ClaimsPrincipal();
        var subject = token.FindFirst("sub");
        var external = new ExternalIdentity(
            context.Scheme.Name,
            subject?.Issuer ?? string.Empty,
            subject?.Value ?? string.Empty,
            token.FindFirstValue("name") ?? token.FindFirstValue("preferred_username"),
            token.FindFirstValue("email"),
            [.. token.Claims]);

        var signIn = context.HttpContext.RequestServices.GetRequiredService<IExternalSignInService>();
        var result = await signIn.SignInAsync(external, context.HttpContext.RequestAborted).ConfigureAwait(false);
        switch (result)
        {
            case ExternalSignInResult.SignedIn user:
                context.Principal = SessionPrincipal.Create(user, context.Scheme.Name, identity.Value.ClaimsIdentity.SecurityStampClaimType);
                break;
            case ExternalSignInResult.Rejected rejected:
                context.Fail(rejected.Reason);
                break;
        }
    }

    /// <summary>
    /// RP-initiated logout (S1-9c). The SPA signs out with a fetch, which cannot follow a redirect to the provider, so the
    /// end-session URL is handed to <see cref="IdentityProviderSignOut"/> instead of being sent as a redirect. No ID token
    /// is kept (SaveTokens is off), so the request names the client instead of carrying an id_token_hint.
    /// </summary>
    public override Task RedirectToIdentityProviderForSignOut(RedirectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!string.IsNullOrEmpty(context.ProtocolMessage.IssuerAddress))
        {
            context.ProtocolMessage.ClientId = context.Options.ClientId;
            // The handler adds the state only after this event, when it sends the redirect itself.
            context.ProtocolMessage.State = context.Options.StateDataFormat.Protect(context.Properties);
            IdentityProviderSignOut.SetUrl(context.HttpContext, context.ProtocolMessage.CreateLogoutRequestUrl());
        }

        context.HandleResponse();
        return Task.CompletedTask;
    }

    public override Task RemoteFailure(RemoteFailureContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Rejections by the sign-in service are already logged; anything else is a protocol failure (state, nonce,
        // signature, audience). Its message may describe the token, so only a code is logged and shown.
        var message = context.Failure?.Message ?? string.Empty;
        var reason = ShownReasons.Contains(message) ? message : GenericFailure;
        if (reason == GenericFailure)
        {
            AccessLog.SignInFailed(logger, context.Scheme.Name, IdentityProviderOptions.Oidc, ProtocolError);
        }

        context.Response.Redirect(FailedSignInRedirect + reason);
        context.HandleResponse();
        return Task.CompletedTask;
    }
}
