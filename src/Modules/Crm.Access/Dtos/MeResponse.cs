namespace Crm.Access.Dtos;

/// <summary>
/// The signed-in user's own account: profile from the CRM's user record, roles from this session's sign-in, and the
/// session's idle timeout so the SPA can warn before it (S1-9b).
/// </summary>
internal sealed record MeResponse(Guid Id, string DisplayName, string? Email, IReadOnlyList<string> Roles, int IdleTimeoutSeconds);
