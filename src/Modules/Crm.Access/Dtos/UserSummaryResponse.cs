namespace Crm.Access.Dtos;

/// <summary>
/// A CRM user as an admin sees them. Roles are not listed: they come from the identity provider with each sign-in and
/// are not stored (SCIM groups arrive in S2B). <paramref name="Version"/> is sent back to change the user, so a change
/// made by someone else in between is refused (409).
/// </summary>
internal sealed record UserSummaryResponse(Guid Id, string DisplayName, string? Email, bool IsDisabled, DateTimeOffset LastSignInAt, string Version);
