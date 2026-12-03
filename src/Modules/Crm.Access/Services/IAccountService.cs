using Crm.Access.Dtos;

namespace Crm.Access.Services;

/// <summary>The signed-in user's view of their own account, and the identity providers they may sign in through.</summary>
internal interface IAccountService
{
    /// <summary>True when <paramref name="provider"/> is an identity provider on the allow-list (Auth:IdentityProviders).</summary>
    bool IsAllowedProvider(string provider);

    /// <summary>The allow-listed identity providers, and the Development personas when dev login is on.</summary>
    SignInOptionsResponse GetSignInOptions();

    /// <summary>The current user's account. Throws NotFoundException when the session's user is not in the CRM.</summary>
    Task<MeResponse> GetCurrentAsync(CancellationToken cancellationToken);
}
