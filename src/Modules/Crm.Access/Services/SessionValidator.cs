using Crm.Access.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crm.Access.Services;

internal sealed class SessionValidator(AccessDbContext db) : ISessionValidator
{
    public Task<bool> IsCurrentAsync(Guid userId, string securityStamp, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && !u.IsDisabled && u.SecurityStamp == securityStamp, cancellationToken);
}
