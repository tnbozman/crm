using System.Security.Claims;
using Crm.Access.Security;
using Crm.SharedKernel.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Crm.Access.Services;

internal sealed class DevLoginService(IExternalSignInService signIn, IOptions<IdentityOptions> identity) : IDevLoginService
{
    public async Task<ClaimsPrincipal> SignInAsync(string persona, CancellationToken cancellationToken)
    {
        var known = DevPersonas.Find(persona) ?? throw new NotFoundException($"No development persona named {persona}.");
        var result = await signIn.SignInPersonaAsync(known, cancellationToken).ConfigureAwait(false);
        return result switch
        {
            ExternalSignInResult.SignedIn user => SessionPrincipal.Create(user, DevPersonas.Provider, identity.Value.ClaimsIdentity.SecurityStampClaimType),
            ExternalSignInResult.Rejected rejected => throw new ForbiddenException($"Sign-in rejected: {rejected.Reason}."),
            _ => throw new InvalidOperationException($"Unexpected sign-in result {result.GetType().Name}."),
        };
    }
}
