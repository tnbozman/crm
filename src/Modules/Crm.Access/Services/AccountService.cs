using Crm.Access.Dtos;
using Crm.Access.Mapping;
using Crm.Access.Persistence;
using Crm.Access.Security;
using Crm.SharedKernel.Errors;
using Crm.SharedKernel.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Crm.Access.Services;

internal sealed class AccountService(AccessDbContext db, ICurrentUser currentUser, IOptions<AuthOptions> options) : IAccountService
{
    public bool IsAllowedProvider(string provider) => options.Value.Find(provider) is not null;

    public async Task<MeResponse> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == currentUser.UserId, cancellationToken).ConfigureAwait(false);
        return user?.ToMeResponse(currentUser.Roles) ?? throw new NotFoundException("The signed-in user is not in the CRM.");
    }
}
