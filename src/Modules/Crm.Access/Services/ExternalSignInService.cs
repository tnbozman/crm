using Crm.Access.Models;
using Crm.Access.Persistence;
using Crm.Access.Persistence.Messaging;
using Crm.Access.Security;
using Crm.Access.Telemetry;
using Crm.Mediator.Contracts.Access;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crm.Access.Services;

/// <summary>
/// External login only (ADR-004): users are found by issuer + subject, never by email; the first sign-in creates the user
/// with no password; later sign-ins refresh the profile. Roles come from the provider's claims through its mapper.
/// </summary>
internal sealed class ExternalSignInService(
    AccessDbContext db,
    UserManager<User> users,
    IOutbox outbox,
    IOptions<AuthOptions> options,
    IEnumerable<IExternalClaimsMapper> mappers,
    TimeProvider clock,
    ILogger<ExternalSignInService> logger) : IExternalSignInService
{
    public async Task<ExternalSignInResult> SignInAsync(ExternalIdentity identity, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);

        var provider = options.Value.Find(identity.Provider);
        if (provider is null || !provider.IsIssuer(identity.Issuer))
        {
            return Reject(identity.Provider, provider?.Protocol ?? "unknown", ExternalSignInResult.UnknownIssuer);
        }

        if (string.IsNullOrWhiteSpace(identity.Subject))
        {
            return Reject(provider.Name, provider.Protocol, ExternalSignInResult.MissingSubject);
        }

        var mapper = mappers.SingleOrDefault(m => string.Equals(m.Name, provider.ClaimsMapper, StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"No claims mapper named {provider.ClaimsMapper} for identity provider {provider.Name}.");
        var displayName = string.IsNullOrWhiteSpace(identity.DisplayName) ? identity.Subject : identity.DisplayName;
        var now = clock.GetUtcNow();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var user = await users.FindByLoginAsync(identity.Issuer, identity.Subject).ConfigureAwait(false);
        if (user is null)
        {
            user = new User(Guid.CreateVersion7(now), displayName, identity.Email, now);
            Require(await users.CreateAsync(user).ConfigureAwait(false));
            Require(await users.AddLoginAsync(user, new UserLoginInfo(identity.Issuer, identity.Subject, provider.Name)).ConfigureAwait(false));
            outbox.Enqueue(new AccessUserCreated(user.Id, provider.Name));
        }
        else if (user.IsDisabled)
        {
            return Reject(provider.Name, provider.Protocol, ExternalSignInResult.UserDisabled);
        }
        else
        {
            user.RecordSignIn(displayName, identity.Email, now);
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        AccessLog.SignInSucceeded(logger, user.Id, provider.Name, provider.Protocol);
        return new ExternalSignInResult.SignedIn(user.Id, user.DisplayName, user.SecurityStamp!, mapper.MapRoles(provider.Name, identity.Claims));
    }

    private ExternalSignInResult.Rejected Reject(string provider, string protocol, string reason)
    {
        AccessLog.SignInFailed(logger, provider, protocol, reason);
        return new ExternalSignInResult.Rejected(reason);
    }

    private static void Require(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Identity refused the change: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
        }
    }
}
