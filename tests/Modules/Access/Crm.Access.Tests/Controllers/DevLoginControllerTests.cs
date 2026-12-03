using System.Net;
using System.Net.Http.Json;
using Crm.Access.Dtos;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Crm.Testing.Builders;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Controllers;

/// <summary>S1-7: the offline Development sign-in as a Keycloak persona, without Keycloak.</summary>
[Trait("Category", TestCategories.Integration)]
public sealed class DevLoginControllerTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static WebApplicationFactoryClientOptions Https => new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false };

    [Fact]
    public async Task DevLogin_InDevelopmentWithFlag_SignsInSelectedPersona()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = factory.CreateClient(Https);

        using var signIn = await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/sales", UriKind.Relative), content: null, Cancellation);

        signIn.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var me = (await client.GetFromJsonAsync<MeResponse>(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation)).ShouldNotBeNull();
        (me.DisplayName, me.Email).ShouldBe(("Sam Sales", "sales@crm.example"));
        me.Roles.ShouldBe([Roles.Sales]);
    }

    [Fact]
    public async Task DevLogin_SamePersonaTwice_IsTheSameUser()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var first = factory.CreateClient(Https);
        using var second = factory.CreateClient(Https);

        (await first.PostAsync(new Uri("/api/v1/access/dev-sign-in/finance", UriKind.Relative), null, Cancellation)).Dispose();
        (await second.PostAsync(new Uri("/api/v1/access/dev-sign-in/finance", UriKind.Relative), null, Cancellation)).Dispose();

        var a = await first.GetFromJsonAsync<MeResponse>(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation);
        var b = await second.GetFromJsonAsync<MeResponse>(new Uri("/api/v1/access/me", UriKind.Relative), Cancellation);
        a.ShouldNotBeNull().Id.ShouldBe(b.ShouldNotBeNull().Id);
    }

    [Fact]
    public async Task DevLogin_UnknownPersona_Returns404()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = factory.CreateClient(Https);

        using var response = await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/root", UriKind.Relative), content: null, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DevLogin_Endpoint_NotMapped_WhenDisabled()
    {
        await using var factory = new AccessApiFactory(database.ConnectionString, devLogin: false);
        using var client = factory.CreateClientFor(new TestUserBuilder().WithRoles(Roles.Admin).Build());

        using var response = await client.PostAsync(new Uri("/api/v1/access/dev-sign-in/admin", UriKind.Relative), content: null, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .ShouldNotContain(e => (e.RoutePattern.RawText ?? "").Contains("dev-sign-in", StringComparison.Ordinal));
    }
}
