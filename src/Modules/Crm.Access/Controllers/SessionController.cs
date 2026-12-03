using Crm.Access.Dtos;
using Crm.Access.Security;
using Crm.Access.Services;
using Crm.SharedKernel.Errors;
using Crm.SharedKernel.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Access.Controllers;

/// <summary>Starting a sign-in at an allow-listed identity provider, and ending the CRM session (ADR-004).</summary>
[ApiController]
[Route("api/v1/access")]
internal sealed class SessionController(IAccountService accounts) : ControllerBase
{
    /// <summary>How a visitor may sign in, for the sign-in page. Names only: no client IDs, authorities or secrets.</summary>
    [HttpGet("sign-in-options")]
    [Authorize(Policy = AccessAuthentication.SignInPolicy)]
    [ProducesResponseType<SignInOptionsResponse>(StatusCodes.Status200OK)]
    public ActionResult<SignInOptionsResponse> SignInOptions(CancellationToken cancellationToken) => accounts.GetSignInOptions();

    /// <summary>Redirects the browser to the identity provider (code flow with PKCE); it returns to <paramref name="returnUrl"/>.</summary>
    [HttpGet("sign-in/{provider}")]
    [Authorize(Policy = AccessAuthentication.SignInPolicy)]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult SignIn(string provider, [FromQuery] string? returnUrl, CancellationToken cancellationToken)
    {
        if (!accounts.IsAllowedProvider(provider))
        {
            throw new NotFoundException($"No identity provider named {provider}.");
        }

        returnUrl ??= "/";
        if (!Url.IsLocalUrl(returnUrl))
        {
            throw new RequestValidationException(new Dictionary<string, string[]> { ["returnUrl"] = ["Must be a path in this application."] });
        }

        return Challenge(new AuthenticationProperties { RedirectUri = returnUrl }, provider);
    }

    /// <summary>
    /// Ends the CRM session, and returns the URL that ends the identity provider's session when the user signed in
    /// through one that supports it (RP-initiated logout). The SPA navigates there.
    /// </summary>
    [HttpPost("sign-out")]
    [Authorize(Policy = Policies.SignedIn)]
    [ProducesResponseType<SignOutResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SignOutResponse>> SignOut(CancellationToken cancellationToken)
    {
        var provider = User.FindFirst(AccessAuthentication.IdentityProviderClaim)?.Value;
        await HttpContext.SignOutAsync(AccessAuthentication.CookieScheme).ConfigureAwait(false);
        var url = provider is not null && accounts.IsAllowedProvider(provider)
            ? await IdentityProviderSignOut.GetUrlAsync(HttpContext, provider).ConfigureAwait(false)
            : null;
        return new SignOutResponse(url);
    }
}
