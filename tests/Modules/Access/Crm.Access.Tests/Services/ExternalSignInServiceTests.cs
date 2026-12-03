using System.Security.Claims;
using System.Text.Json;
using Crm.Access.Models;
using Crm.Access.Services;
using Crm.Mediator.Contracts.Access;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Services;

[Trait("Category", TestCategories.Integration)]
public sealed class ExternalSignInServiceTests(AccessDatabase database) : IClassFixture<AccessDatabase>
{
    private const string KeycloakIssuer = "http://localhost:8080/realms/crm";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FirstExternalSignIn_CreatesUser_WithIssuerAndSubjectAndNoPasswordHash()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);

        var result = await access.SignInAsync(Identity("subject-1", "Sam Sales", "sales@crm.example", "Sales"), Cancellation);

        var signedIn = result.ShouldBeOfType<ExternalSignInResult.SignedIn>();
        signedIn.Roles.ShouldBe([Roles.Sales]);
        await using var db = database.CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.Id == signedIn.UserId, Cancellation);
        user.DisplayName.ShouldBe("Sam Sales");
        user.Email.ShouldBe("sales@crm.example");
        user.PasswordHash.ShouldBeNull();
        var login = await db.UserLogins.SingleAsync(l => l.UserId == user.Id, Cancellation);
        (login.LoginProvider, login.ProviderKey, login.ProviderDisplayName).ShouldBe((KeycloakIssuer, "subject-1", "keycloak-oidc"));
    }

    [Fact]
    public async Task FirstExternalSignIn_WritesUserCreatedToTheOutbox_WithTheIdOnly()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);

        var signedIn = (ExternalSignInResult.SignedIn)await access.SignInAsync(Identity("subject-event", "Eve Event", "eve@crm.example"), Cancellation);

        await using var db = database.CreateDbContext();
        var message = await db.OutboxMessages.SingleAsync(Cancellation);
        message.Type.ShouldBe(typeof(AccessUserCreated).FullName);
        JsonSerializer.Deserialize<AccessUserCreated>(message.Payload, JsonSerializerOptions.Web)
            .ShouldBe(new AccessUserCreated(signedIn.UserId, "keycloak-oidc"));
        message.Payload.ShouldNotContain("eve@crm.example", Case.Insensitive, "integration events carry IDs, not personal data");
    }

    [Fact]
    public async Task SecondSignIn_UpdatesDisplayNameAndEmail_DoesNotDuplicate()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        var first = (ExternalSignInResult.SignedIn)await access.SignInAsync(Identity("subject-2", "Old Name", "old@crm.example"), Cancellation);

        var second = (ExternalSignInResult.SignedIn)await access.SignInAsync(Identity("subject-2", "New Name", "new@crm.example"), Cancellation);

        second.UserId.ShouldBe(first.UserId);
        await using var db = database.CreateDbContext();
        var user = await db.Users.SingleAsync(Cancellation);
        (user.DisplayName, user.Email).ShouldBe(("New Name", "new@crm.example"));
        (await db.OutboxMessages.CountAsync(Cancellation)).ShouldBe(1, "only the first sign-in creates a user");
    }

    [Fact]
    public async Task SameSubject_FromDifferentIssuer_IsADifferentLogin()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database, ("other-oidc", "https://other.example/realms/crm"));
        var keycloak = (ExternalSignInResult.SignedIn)await access.SignInAsync(Identity("shared-subject", "Keycloak User", "same@crm.example"), Cancellation);

        var other = (ExternalSignInResult.SignedIn)await access.SignInAsync(
            new ExternalIdentity("other-oidc", "https://other.example/realms/crm", "shared-subject", "Other User", "same@crm.example", []), Cancellation);

        other.UserId.ShouldNotBe(keycloak.UserId, "the key is issuer + subject, and an email match never links accounts");
        await using var db = database.CreateDbContext();
        (await db.Users.CountAsync(Cancellation)).ShouldBe(2);
    }

    [Fact]
    public async Task DisabledUser_IsRejected_OnSignIn()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        var signedIn = (ExternalSignInResult.SignedIn)await access.SignInAsync(Identity("subject-3", "Dee Disabled", null), Cancellation);
        await using (var db = database.CreateDbContext())
        {
            (await db.Users.SingleAsync(u => u.Id == signedIn.UserId, Cancellation)).Disable();
            await db.SaveChangesAsync(Cancellation);
        }

        var result = await access.SignInAsync(Identity("subject-3", "Dee Disabled", null), Cancellation);

        result.ShouldBe(new ExternalSignInResult.Rejected(ExternalSignInResult.UserDisabled));
        access.Logs.ShouldContain(e => e.EventId.Name == "crm.access.sign_in_failed" && e.Line.Contains(ExternalSignInResult.UserDisabled));
    }

    [Fact]
    public async Task UnknownIssuer_IsRejected()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);

        var result = await access.SignInAsync(
            new ExternalIdentity("keycloak-oidc", "https://attacker.example/realms/crm", "subject-4", "Mallory", null, []), Cancellation);

        result.ShouldBe(new ExternalSignInResult.Rejected(ExternalSignInResult.UnknownIssuer));
        await using var db = database.CreateDbContext();
        (await db.Users.CountAsync(Cancellation)).ShouldBe(0);
    }

    [Fact]
    public async Task UnknownProvider_IsRejected()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);

        var result = await access.SignInAsync(new ExternalIdentity("not-configured", KeycloakIssuer, "subject-5", "Nobody", null, []), Cancellation);

        result.ShouldBe(new ExternalSignInResult.Rejected(ExternalSignInResult.UnknownIssuer));
    }

    [Fact]
    public async Task SuccessfulSignIn_LogsSignInSucceeded_WithTheUserIdOnly()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);

        var signedIn = (ExternalSignInResult.SignedIn)await access.SignInAsync(Identity("subject-6", "Lou Logged", "lou@crm.example"), Cancellation);

        var entry = access.Logs.Single(e => e.EventId.Name == "crm.access.sign_in_succeeded");
        entry.EventId.Id.ShouldBe(2001);
        entry.Line.ShouldContain(signedIn.UserId.ToString());
        entry.Line.ShouldNotContain("lou@crm.example");
        entry.Line.ShouldNotContain("Lou Logged");
    }

    [Fact]
    public async Task Schema_HasNoUsableCredentialColumns()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        await access.SignInAsync(Identity("subject-7", "Pat Password", null, "Admin"), Cancellation);
        await access.SignInAsync(Identity("subject-8", "Quinn", null), Cancellation);

        await using var db = database.CreateDbContext();
        (await db.Users.CountAsync(u => u.PasswordHash != null, Cancellation)).ShouldBe(0);
    }

    [Fact]
    public async Task UserManager_RefusesToSetAPassword()
    {
        await database.ResetAsync();
        await using var access = AccessServices.Create(database);
        var signedIn = (ExternalSignInResult.SignedIn)await access.SignInAsync(Identity("subject-9", "Robin", null), Cancellation);
        var users = access.Get<UserManager<User>>();
        var user = (await users.FindByIdAsync(signedIn.UserId.ToString())).ShouldNotBeNull();

        var result = await users.AddPasswordAsync(user, "Correct-Horse-Battery-Staple-1");

        result.Succeeded.ShouldBeFalse();
        result.Errors.Select(e => e.Code).ShouldContain("PasswordsNotAccepted");
        (await users.HasPasswordAsync(user)).ShouldBeFalse();
    }

    private static ExternalIdentity Identity(string subject, string displayName, string? email, params string[] roles) =>
        new("keycloak-oidc", KeycloakIssuer, subject, displayName, email, [.. roles.Select(r => new Claim("roles", r))]);
}
