using System.Net;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Crm.Testing.Builders;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Controllers;

/// <summary>ADR-004: the CRM holds no passwords, so no endpoint registers, signs in with, resets or changes one.</summary>
[Trait("Category", TestCategories.Integration)]
public sealed class PasswordEndpointTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>, IDisposable
{
    private readonly AccessApiFactory factory = new(database.ConnectionString);

    public void Dispose() => factory.Dispose();

    [Fact]
    public void PasswordEndpoints_DoNotExist_InTheRouteTable()
    {
        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => e.RoutePattern.RawText ?? string.Empty)
            .ToList();

        routes.ShouldNotBeEmpty();
        routes.ShouldAllBe(route =>
            !route.Contains("password", StringComparison.OrdinalIgnoreCase)
            && !route.Contains("register", StringComparison.OrdinalIgnoreCase)
            && !route.Contains("login", StringComparison.OrdinalIgnoreCase)
            && !route.Contains("account", StringComparison.OrdinalIgnoreCase)
            && !route.Contains("manage", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("/register")]
    [InlineData("/login")]
    [InlineData("/forgotPassword")]
    [InlineData("/resetPassword")]
    [InlineData("/manage/info")]
    [InlineData("/Account/Login")]
    [InlineData("/api/v1/access/password")]
    public async Task PasswordEndpoints_DoNotAcceptAPost(string path)
    {
        using var client = factory.CreateClientFor(new TestUserBuilder().WithRoles(Roles.Admin).Build());
        using var body = new StringContent("""{"email":"robin@crm.example","password":"Correct-Horse-Battery-Staple-1"}""", System.Text.Encoding.UTF8, "application/json"); // gitleaks:allow (synthetic, proves no password endpoint)

        using var response = await client.PostAsync(new Uri(path, UriKind.Relative), body, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
    }
}
