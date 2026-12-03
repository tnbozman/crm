namespace Crm.Access.Dtos;

/// <summary>The signed-in user's own account: profile from the CRM's user record, roles from this session's sign-in.</summary>
internal sealed record MeResponse(Guid Id, string DisplayName, string? Email, IReadOnlyList<string> Roles);
