using System.Security.Claims;
using Crm.Access.Services;
using Crm.SharedKernel.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crm.Access.Security;

/// <summary>
/// Sign-in (ADR-004): one generic OpenID Connect scheme per allow-listed identity provider, code flow with PKCE, and the
/// CRM's own session cookie. The API never redirects: an anonymous call gets 401 and a forbidden one 403.
/// </summary>
internal static class AccessAuthentication
{
    public const string CookieScheme = CrmAuthentication.SessionScheme;

    /// <summary>Open to anonymous callers: starting a sign-in. Used only by SessionController.SignIn.</summary>
    public const string SignInPolicy = "Access:SignIn";

    /// <summary>The session claim naming the identity provider the user signed in through.</summary>
    public const string IdentityProviderClaim = "crm:idp";

    public static IServiceCollection AddAccessAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<OidcSignInEvents>();
        // Only the policy: the host adds authorisation itself (AddCrmAuthorization).
        services.Configure<AuthorizationOptions>(authorization => authorization.AddPolicy(SignInPolicy, policy => policy.RequireAssertion(_ => true)));
        var builder = services.AddAuthentication(CookieScheme).AddCookie(CookieScheme, cookie =>
        {
            cookie.Cookie.Name = "__Host-crm-session";
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            cookie.Cookie.SameSite = SameSiteMode.Strict; // set on the IdP callback; the SPA's own calls are same-site (S1-8)
            // Idle timeout (S1-9b): ExpireTimeSpan comes from Auth:Session below, and every authenticated request renews
            // the cookie, so the session ends exactly IdleTimeout after the last request. The framework's own sliding
            // renewal waits until half the window has passed, which would end sessions up to half the window early.
            cookie.SlidingExpiration = false;
            cookie.Events.OnValidatePrincipal = ValidateSessionAsync;
            cookie.Events.OnRedirectToLogin = context => Status(context, StatusCodes.Status401Unauthorized);
            cookie.Events.OnRedirectToAccessDenied = context => Status(context, StatusCodes.Status403Forbidden);
        });

        services.AddOptions<CookieAuthenticationOptions>(CookieScheme)
            .Configure<IOptions<AuthOptions>>((cookie, auth) => cookie.ExpireTimeSpan = auth.Value.Session.IdleTimeout);

        var devLogin = configuration.GetValue<bool>($"{AuthOptions.SectionName}:DevLogin:Enabled");
        services.Configure<MvcOptions>(mvc => mvc.Conventions.Add(new DevLoginConvention(devLogin)));

        // Schemes are fixed at startup from configuration; AuthOptionsValidator fails startup on a bad or duplicate entry.
        var providers = configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>()?.IdentityProviders ?? [];
        foreach (var provider in providers.Where(p => p.Protocol == IdentityProviderOptions.Oidc && !string.IsNullOrWhiteSpace(p.Name))
                     .DistinctBy(p => p.Name, StringComparer.Ordinal))
        {
            builder.AddOpenIdConnect(provider.Name, oidc => Configure(oidc, provider));
            services.AddOptions<OpenIdConnectOptions>(provider.Name)
                .Configure<IHostEnvironment>((oidc, environment) => oidc.RequireHttpsMetadata = !environment.IsDevelopment());
        }

        return services;
    }

    /// <summary>
    /// Every cookie session request: the user must still be enabled with the session's security stamp (S1-10), so a
    /// disable ends live sessions on their next request. Then the cookie is renewed for the idle timeout (S1-9b).
    /// </summary>
    private static async Task ValidateSessionAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var stampType = context.HttpContext.RequestServices.GetRequiredService<IOptions<IdentityOptions>>().Value.ClaimsIdentity.SecurityStampClaimType;
        var current = Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            && principal?.FindFirstValue(stampType) is { } stamp
            && await context.HttpContext.RequestServices.GetRequiredService<ISessionValidator>()
                .IsCurrentAsync(userId, stamp, context.HttpContext.RequestAborted).ConfigureAwait(false);
        if (!current)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieScheme).ConfigureAwait(false);
            return;
        }

        context.ShouldRenew = true;
    }

    private static void Configure(OpenIdConnectOptions oidc, IdentityProviderOptions provider)
    {
        oidc.SignInScheme = CookieScheme;
        oidc.EventsType = typeof(OidcSignInEvents);
        oidc.Authority = provider.Authority;
        if (!string.IsNullOrWhiteSpace(provider.MetadataAddress))
        {
            oidc.MetadataAddress = provider.MetadataAddress;
        }

        oidc.ClientId = provider.ClientId;
        oidc.ClientSecret = provider.ClientSecret;
        oidc.CallbackPath = $"/signin-oidc/{provider.Name}";
        oidc.SignedOutCallbackPath = $"/signout-callback-oidc/{provider.Name}";
        oidc.RemoteSignOutPath = $"/signout-oidc/{provider.Name}";
        oidc.ResponseType = OpenIdConnectResponseType.Code;
        oidc.ResponseMode = OpenIdConnectResponseMode.Query;
        oidc.UsePkce = true;
        oidc.SaveTokens = false;
        oidc.MapInboundClaims = false;
        oidc.GetClaimsFromUserInfoEndpoint = false;
        oidc.Scope.Clear();
        oidc.Scope.Add(OpenIdConnectScope.OpenId);
        oidc.Scope.Add("profile");
        oidc.Scope.Add(OpenIdConnectScope.Email);
        oidc.ProtocolValidator.RequireNonce = true;
        oidc.TokenValidationParameters.ValidateIssuer = true;
        oidc.TokenValidationParameters.ValidIssuer = provider.Authority;
        oidc.TokenValidationParameters.ValidateAudience = true;
        oidc.TokenValidationParameters.ValidAudience = provider.ClientId;
        oidc.TokenValidationParameters.NameClaimType = "name";
        oidc.TokenValidationParameters.RoleClaimType = "roles";
    }

    private static Task Status(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
