using System.Net;
using System.Net.Http.Json;
using Crm.Access.Dtos;
using Crm.Access.Services;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Crm.Testing.Builders;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Controllers;

[Trait("Category", TestCategories.Integration)]
public sealed class MeControllerTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>, IDisposable
{
    private const string MePath = "/api/v1/access/me";

    private readonly AccessApiFactory factory = new(database.ConnectionString);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task GetMe_ReturnsTheSignedInUsersProfile_AndSessionRoles()
    {
        var userId = await ExistingUserAsync("me-subject-1", "Sam Sales", "sales@crm.example");
        using var client = factory.CreateClientFor(new TestUserBuilder().WithId(userId).WithRoles(Roles.Sales).Build());

        var me = await client.GetFromJsonAsync<MeResponse>(new Uri(MePath, UriKind.Relative), Cancellation);

        me.ShouldNotBeNull();
        (me.Id, me.DisplayName, me.Email).ShouldBe((userId, "Sam Sales", "sales@crm.example"));
        me.Roles.ShouldBe([Roles.Sales]);
    }

    [Fact]
    public async Task GetMe_ForAUserWithNoCrmRole_Returns200_WithNoRoles()
    {
        var userId = await ExistingUserAsync("me-subject-2", "Nora None", null);
        using var client = factory.CreateClientFor(new TestUserBuilder().WithId(userId).Build());

        var me = await client.GetFromJsonAsync<MeResponse>(new Uri(MePath, UriKind.Relative), Cancellation);

        me.ShouldNotBeNull().Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetMe_ForASessionWhoseUserIsNotInTheCrm_Returns404()
    {
        using var client = factory.CreateClientFor(new TestUserBuilder().WithRoles(Roles.Admin).Build());

        using var response = await client.GetAsync(new Uri(MePath, UriKind.Relative), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetMe_Anonymous_Returns401()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(MePath, UriKind.Relative), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<Guid> ExistingUserAsync(string subject, string name, string? email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IExternalSignInService>().SignInAsync(
            new ExternalIdentity(AccessApiFactory.Provider, AccessApiFactory.Authority, subject, name, email, []), Cancellation);
        return result.ShouldBeOfType<ExternalSignInResult.SignedIn>().UserId;
    }
}
