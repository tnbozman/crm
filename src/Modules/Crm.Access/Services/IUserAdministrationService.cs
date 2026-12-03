using Crm.Access.Dtos;

namespace Crm.Access.Services;

/// <summary>An admin's view of CRM users: list them, and disable or enable one (S1-10).</summary>
internal interface IUserAdministrationService
{
    Task<IReadOnlyList<UserSummaryResponse>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Throws NotFoundException for an unknown user, ConflictException for a stale version or the admin themselves.</summary>
    Task<UserSummaryResponse> DisableAsync(Guid userId, string version, CancellationToken cancellationToken);

    /// <summary>Throws NotFoundException for an unknown user, ConflictException for a stale version.</summary>
    Task<UserSummaryResponse> EnableAsync(Guid userId, string version, CancellationToken cancellationToken);
}
