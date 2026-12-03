namespace Crm.Access.Services;

/// <summary>Turns a validated external identity into a CRM user (created on first sign-in) or a rejection.</summary>
internal interface IExternalSignInService
{
    Task<ExternalSignInResult> SignInAsync(ExternalIdentity identity, CancellationToken cancellationToken);
}
