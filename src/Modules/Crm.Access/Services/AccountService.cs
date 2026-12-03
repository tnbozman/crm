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

    public SignInOptionsResponse GetSignInOptions()
    {
        var auth = options.Value;
        return new SignInOptionsResponse(
            [.. auth.IdentityProviders.Select(p => new SignInProviderResponse(p.Name, p.DisplayName ?? p.Name))],
            auth.DevLogin.Enabled ? [.. DevPersonas.All.Select(p => new DevPersonaResponse(p.Username, p.DisplayName, p.Role))] : []);
    }

    public async Task<MeResponse> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == currentUser.UserId, cancellationToken).ConfigureAwait(false);
        return user?.ToMeResponse(currentUser.Roles, options.Value.Session.IdleTimeout) ?? throw new NotFoundException("The signed-in user is not in the CRM.");
    }
}
