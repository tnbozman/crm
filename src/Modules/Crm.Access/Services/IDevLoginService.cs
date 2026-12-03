using System.Security.Claims;

namespace Crm.Access.Services;

/// <summary>Development-only sign-in as a synthetic persona (S1-7).</summary>
internal interface IDevLoginService
{
    /// <summary>
    /// The session principal for <paramref name="persona"/>. Throws NotFoundException for an unknown persona and
    /// ForbiddenException when that persona's user has been disabled.
    /// </summary>
    Task<ClaimsPrincipal> SignInAsync(string persona, CancellationToken cancellationToken);
}
