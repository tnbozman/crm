using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Crm.Access.Dtos;
using Crm.Access.Services;
using Crm.Mediator.Contracts.Access;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Crm.Testing.Builders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Controllers;

/// <summary>S1-10: an admin lists users and disables or enables them. Roles come from the identity provider.</summary>
[Trait("Category", TestCategories.Integration)]
public sealed class UsersControllerTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>, IDisposable
{
    private const string UsersPath = "/api/v1/access/users";

    private readonly AccessApiFactory factory = new(database.ConnectionString);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => factory.Dispose();

    private HttpClient AdminClient() => factory.CreateClientFor(new TestUserBuilder().WithRoles(Roles.Admin).Build());

    [Fact]
    public async Task ListUsers_AsAdmin_ReturnsEveryUser_WithStatusAndVersion()
    {
        var id = await ExistingUserAsync("list-1", "Lee List", "lee@crm.example");
        using var client = AdminClient();

        var users = await client.GetFromJsonAsync<List<UserSummaryResponse>>(new Uri(UsersPath, UriKind.Relative), Cancellation);

        var lee = users.ShouldNotBeNull().Single(u => u.Id == id);
        (lee.DisplayName, lee.Email, lee.IsDisabled).ShouldBe(("Lee List", "lee@crm.example", false));
        lee.Version.ShouldNotBeNullOrEmpty();
    }

    [Theory]
    [InlineData(Roles.Sales)]
    [InlineData(Roles.Auditor)]
    [InlineData(Roles.ReadOnly)]
    public async Task ListUsers_AsNonAdmin_Returns403(string role)
    {
        using var client = factory.CreateClientFor(new TestUserBuilder().WithRoles(role).Build());

        using var response = await client.GetAsync(new Uri(UsersPath, UriKind.Relative), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DisableUser_AsAdmin_DisablesThem_AndPublishesUserDisabled()
    {
        var id = await ExistingUserAsync("disable-1", "Dee Disable", null);
        var before = await UserAsync(id);
        using var client = AdminClient();

        using var response = await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new ChangeUserStatusRequest(before.Version), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var after = (await response.Content.ReadFromJsonAsync<UserSummaryResponse>(Cancellation)).ShouldNotBeNull();
        after.IsDisabled.ShouldBeTrue();
        after.Version.ShouldNotBe(before.Version);
        (await EventsAsync<UserDisabled>()).ShouldContain(new UserDisabled(id));
    }

    [Fact]
    public async Task DisableUser_ChangesTheSecurityStamp_SoLiveSessionsCanBeEnded()
    {
        var id = await ExistingUserAsync("disable-stamp", "Sid Stamp", null);
        var stamp = await SecurityStampAsync(id);
        using var client = AdminClient();

        (await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new ChangeUserStatusRequest((await UserAsync(id)).Version), Cancellation)).Dispose();

        (await SecurityStampAsync(id)).ShouldNotBe(stamp);
    }

    [Theory]
    [InlineData(Roles.Sales)]
    [InlineData(Roles.Auditor)]
    [InlineData(Roles.ReadOnly)]
    public async Task DisableUser_AsNonAdmin_Returns403_AndChangesNothing(string role)
    {
        var id = await ExistingUserAsync($"disable-denied-{role}", "Nina Notadmin", null);
        var before = await UserAsync(id);
        using var client = factory.CreateClientFor(new TestUserBuilder().WithRoles(role).Build());

        using var response = await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new ChangeUserStatusRequest(before.Version), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await UserAsync(id)).IsDisabled.ShouldBeFalse();
    }

    [Fact]
    public async Task DisableUser_WithAStaleVersion_Returns409()
    {
        var id = await ExistingUserAsync("disable-stale", "Stan Stale", null);
        var read = await UserAsync(id);
        using var client = AdminClient();
        (await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new ChangeUserStatusRequest(read.Version), Cancellation)).Dispose();
        (await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/enable", UriKind.Relative), new ChangeUserStatusRequest((await UserAsync(id)).Version), Cancellation)).Dispose();

        using var response = await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new ChangeUserStatusRequest(read.Version), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict, "another admin changed the user since this one read it");
        (await UserAsync(id)).IsDisabled.ShouldBeFalse();
    }

    [Fact]
    public async Task DisableUser_TheirOwnAccount_Returns409()
    {
        var id = await ExistingUserAsync("disable-self", "Ada Self", null);
        using var client = factory.CreateClientFor(new TestUserBuilder().WithId(id).WithRoles(Roles.Admin).Build());

        using var response = await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new ChangeUserStatusRequest((await UserAsync(id)).Version), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict, "an admin cannot lock themselves out");
    }

    [Fact]
    public async Task DisableUser_Unknown_Returns404()
    {
        using var client = AdminClient();

        using var response = await client.PostAsJsonAsync(new Uri($"{UsersPath}/{Guid.CreateVersion7()}/disable", UriKind.Relative), new ChangeUserStatusRequest("x"), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DisableUser_WithoutAVersion_Returns400()
    {
        var id = await ExistingUserAsync("disable-noversion", "Val Version", null);
        using var client = AdminClient();

        using var response = await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new { }, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task EnableUser_AsAdmin_EnablesThem_AndPublishesUserEnabled()
    {
        var id = await ExistingUserAsync("enable-1", "Ena Enable", null);
        using var client = AdminClient();
        (await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/disable", UriKind.Relative), new ChangeUserStatusRequest((await UserAsync(id)).Version), Cancellation)).Dispose();

        using var response = await client.PostAsJsonAsync(new Uri($"{UsersPath}/{id}/enable", UriKind.Relative), new ChangeUserStatusRequest((await UserAsync(id)).Version), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<UserSummaryResponse>(Cancellation)).ShouldNotBeNull().IsDisabled.ShouldBeFalse();
        (await EventsAsync<UserEnabled>()).ShouldContain(new UserEnabled(id));
    }

    private async Task<Guid> ExistingUserAsync(string subject, string name, string? email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IExternalSignInService>().SignInAsync(
            new ExternalIdentity(AccessApiFactory.Provider, AccessApiFactory.Authority, subject, name, email, []), Cancellation);
        return result.ShouldBeOfType<ExternalSignInResult.SignedIn>().UserId;
    }

    private async Task<UserSummaryResponse> UserAsync(Guid id)
    {
        using var client = AdminClient();
        var users = await client.GetFromJsonAsync<List<UserSummaryResponse>>(new Uri(UsersPath, UriKind.Relative), Cancellation);
        return users.ShouldNotBeNull().Single(u => u.Id == id);
    }

    private async Task<string?> SecurityStampAsync(Guid id)
    {
        await using var db = database.CreateDbContext();
        return await db.Users.Where(u => u.Id == id).Select(u => u.SecurityStamp).SingleAsync(Cancellation);
    }

    private async Task<List<T>> EventsAsync<T>()
    {
        await using var db = database.CreateDbContext();
        var payloads = await db.OutboxMessages.Where(m => m.Type == typeof(T).FullName).Select(m => m.Payload).ToListAsync(Cancellation);
        return [.. payloads.Select(p => JsonSerializer.Deserialize<T>(p, JsonSerializerOptions.Web)!)];
    }
}
