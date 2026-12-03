namespace Crm.Access.Dtos;

/// <summary>
/// The CRM session has ended. When the session came from an identity provider that supports RP-initiated logout, the
/// SPA navigates to <paramref name="IdentityProviderSignOutUrl"/> to end the provider's session too (S1-9c).
/// </summary>
internal sealed record SignOutResponse(string? IdentityProviderSignOutUrl);
