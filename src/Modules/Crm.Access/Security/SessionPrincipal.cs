using System.Security.Claims;
using Crm.Access.Services;

namespace Crm.Access.Security;

/// <summary>
/// The CRM session's principal (ADR-004): user ID, display name, provider, security stamp and mapped roles only.
/// No token claims, tokens or email addresses.
/// </summary>
internal static class SessionPrincipal
{
    public static ClaimsPrincipal Create(ExternalSignInResult.SignedIn user, string provider, string securityStampClaimType)
    {
        ArgumentNullException.ThrowIfNull(user);

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(AccessAuthentication.IdentityProviderClaim, provider),
            new(securityStampClaimType, user.SecurityStamp),
            .. user.Roles.Select(role => new Claim(ClaimTypes.Role, role)),
        ];
        return new ClaimsPrincipal(new ClaimsIdentity(claims, provider, ClaimTypes.Name, ClaimTypes.Role));
    }
}
