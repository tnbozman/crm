using Crm.Access.Dtos;
using Crm.Access.Mapping;
using Crm.Access.Models;
using Crm.Access.Persistence;
using Crm.Access.Persistence.Messaging;
using Crm.Mediator.Contracts.Access;
using Crm.SharedKernel.Errors;
using Crm.SharedKernel.Security;
using Microsoft.EntityFrameworkCore;

namespace Crm.Access.Services;

internal sealed class UserAdministrationService(AccessDbContext db, IOutbox outbox, ICurrentUser currentUser) : IUserAdministrationService
{
    public async Task<IReadOnlyList<UserSummaryResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var users = await db.Users.AsNoTracking().OrderBy(u => u.DisplayName).ThenBy(u => u.Id).ToListAsync(cancellationToken).ConfigureAwait(false);
        return [.. users.Select(u => u.ToSummary())];
    }

    public Task<UserSummaryResponse> DisableAsync(Guid userId, string version, CancellationToken cancellationToken)
    {
        if (userId == currentUser.UserId)
        {
            throw new ConflictException("An admin cannot disable their own account.");
        }

        return ChangeAsync(userId, version, user =>
        {
            user.Disable();
            outbox.Enqueue(new UserDisabled(user.Id));
        }, cancellationToken);
    }

    public Task<UserSummaryResponse> EnableAsync(Guid userId, string version, CancellationToken cancellationToken) =>
        ChangeAsync(userId, version, user =>
        {
            user.Enable();
            outbox.Enqueue(new UserEnabled(user.Id));
        }, cancellationToken);

    private async Task<UserSummaryResponse> ChangeAsync(Guid userId, string version, Action<User> change, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException($"No user {userId}.");

        // The concurrency stamp is the version the admin read. EF Core also checks it in the UPDATE, so a change saved
        // by someone else between this read and the save is refused too.
        db.Entry(user).Property(u => u.ConcurrencyStamp).OriginalValue = version;
        if (!string.Equals(user.ConcurrencyStamp, version, StringComparison.Ordinal))
        {
            throw new ConflictException($"User {userId} changed since version {version} was read.");
        }

        change(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            throw new ConflictException($"User {userId} changed while it was being saved.", conflict);
        }

        return user.ToSummary();
    }
}
