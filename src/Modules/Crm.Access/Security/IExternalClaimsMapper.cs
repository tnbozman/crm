using System.Security.Claims;

namespace Crm.Access.Security;

/// <summary>
/// Maps one kind of identity provider's claims to CRM roles (<see cref="Crm.SharedKernel.Security.Roles"/>).
/// Selected per provider by <see cref="IdentityProviderOptions.ClaimsMapper"/>; unknown roles are dropped and logged.
/// </summary>
internal interface IExternalClaimsMapper
{
    /// <summary>The name configuration uses to pick this mapper.</summary>
    string Name { get; }

    IReadOnlyList<string> MapRoles(string provider, IEnumerable<Claim> claims);
}
