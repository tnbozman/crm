using Crm.Access.Security;
using Crm.Access.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Crm.Access.Controllers;

/// <summary>
/// Development only (S1-7): sign in as a synthetic persona without Keycloak. Not mapped unless Auth:DevLogin:Enabled,
/// which startup validation refuses outside Development (<see cref="DevLoginConvention"/>, <see cref="AuthOptionsValidator"/>).
/// </summary>
[ApiController]
[Route("api/v1/access/dev-sign-in")]
internal sealed class DevLoginController(IDevLoginService devLogin) : ControllerBase
{
    [HttpPost("{persona}")]
    [Authorize(Policy = AccessAuthentication.SignInPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SignIn(string persona, CancellationToken cancellationToken)
    {
        var principal = await devLogin.SignInAsync(persona, cancellationToken).ConfigureAwait(false);
        await HttpContext.SignInAsync(AccessAuthentication.CookieScheme, principal).ConfigureAwait(false);
        return NoContent();
    }
}
