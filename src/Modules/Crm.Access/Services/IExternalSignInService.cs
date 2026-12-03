using Crm.Access.Security;

namespace Crm.Access.Services;

/// <summary>Turns a validated external identity into a CRM user (created on first sign-in) or a rejection.</summary>
internal interface IExternalSignInService
{
    Task<ExternalSignInResult> SignInAsync(ExternalIdentity identity, CancellationToken cancellationToken);

    /// <summary>
    /// Development only (S1-7): signs a synthetic persona in with its own role, as the same user each time.
    /// Throws when Auth:DevLogin is off, so no other environment can reach it.
    /// </summary>
    Task<ExternalSignInResult> SignInPersonaAsync(DevPersona persona, CancellationToken cancellationToken);
}
