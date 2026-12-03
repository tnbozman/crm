using System.Net;
using System.Net.Http.Json;
using Crm.Access.Dtos;
using Crm.SharedKernel.Security;
using Crm.Testing;
using Crm.Testing.Builders;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Controllers;

[Trait("Category", TestCategories.Integration)]
public sealed class SessionControllerTests(AccessHostDatabase database) : IClassFixture<AccessHostDatabase>, IDisposable
{
    private readonly AccessApiFactory factory = new(database.ConnectionString);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task SignIn_WithAnAllowedProvider_RedirectsToTheProvider_WithCodeFlowPkceAndNonce()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/api/v1/access/sign-in/keycloak-oidc?returnUrl=/accounts", UriKind.Relative), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var location = response.Headers.Location.ShouldNotBeNull();
        location.GetLeftPart(UriPartial.Path).ShouldBe(AccessApiFactory.AuthorizationEndpoint);
        var query = QueryHelpers.ParseQuery(location.Query);
        query["response_type"].ToString().ShouldBe("code");
        query["client_id"].ToString().ShouldBe("crm-web");
        query["code_challenge_method"].ToString().ShouldBe("S256");
        query["code_challenge"].ToString().ShouldNotBeNullOrEmpty();
        query["nonce"].ToString().ShouldNotBeNullOrEmpty();
        query["redirect_uri"].ToString().ShouldEndWith("/signin-oidc/keycloak-oidc");
        query["scope"].ToString().Split(' ').ShouldBe(["openid", "profile", "email"], ignoreOrder: true);
    }

    [Fact]
    public async Task SignIn_WithAProviderNotOnTheAllowList_Returns404()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/api/v1/access/sign-in/crm-session", UriKind.Relative), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound, "the session cookie scheme is not an identity provider");
    }

    [Theory]
    [InlineData("https://attacker.example/")]
    [InlineData("//attacker.example/")]
    [InlineData("/\\attacker.example/")]
    public async Task SignIn_WithAReturnUrlOutsideTheApp_Returns400(string returnUrl)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(
            new Uri($"/api/v1/access/sign-in/keycloak-oidc?returnUrl={Uri.EscapeDataString(returnUrl)}", UriKind.Relative), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest, "no open redirect");
    }

    [Fact]
    public async Task SignOut_WhenSignedIn_EndsTheSession()
    {
        using var client = factory.CreateClientFor(new TestUserBuilder().WithRoles(Roles.Sales).Build());

        using var response = await client.PostAsync(new Uri("/api/v1/access/sign-out", UriKind.Relative), content: null, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.GetValues("Set-Cookie").ShouldContain(c => c.StartsWith("__Host-crm-session=;", StringComparison.Ordinal));
        var body = (await response.Content.ReadFromJsonAsync<SignOutResponse>(Cancellation)).ShouldNotBeNull();
        body.IdentityProviderSignOutUrl.ShouldBeNull("a session without an identity provider (dev login, tests) has none to sign out of");
    }

    [Fact]
    public async Task SignOut_AfterAnOidcSignIn_ReturnsTheProvidersEndSessionUrl()
    {
        var user = new TestUserBuilder().WithRoles(Roles.Sales).WithClaim("crm:idp", AccessApiFactory.Provider).Build();
        using var client = factory.CreateClientFor(user);

        using var response = await client.PostAsync(new Uri("/api/v1/access/sign-out", UriKind.Relative), content: null, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, "the SPA navigates to the URL itself; a fetch cannot follow a redirect to the IdP");
        var url = new Uri((await response.Content.ReadFromJsonAsync<SignOutResponse>(Cancellation)).ShouldNotBeNull().IdentityProviderSignOutUrl.ShouldNotBeNull());
        url.GetLeftPart(UriPartial.Path).ShouldBe(AccessApiFactory.EndSessionEndpoint);
        var query = QueryHelpers.ParseQuery(url.Query);
        query["client_id"].ToString().ShouldBe("crm-web");
        query["post_logout_redirect_uri"].ToString().ShouldEndWith("/signout-callback-oidc/keycloak-oidc");
        query["state"].ToString().ShouldNotBeNullOrEmpty();
        response.Headers.GetValues("Set-Cookie").ShouldContain(c => c.StartsWith("__Host-crm-session=;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SignOut_Anonymous_Returns401()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(new Uri("/api/v1/access/sign-out", UriKind.Relative), content: null, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SignInOptions_Anonymous_ListsTheAllowedProviders_AndNoPersonas_WhenDevLoginIsOff()
    {
        using var client = factory.CreateClient();

        var options = await client.GetFromJsonAsync<SignInOptionsResponse>(new Uri("/api/v1/access/sign-in-options", UriKind.Relative), Cancellation);

        options.ShouldNotBeNull().Providers.ShouldBe([new SignInProviderResponse(AccessApiFactory.Provider, "Keycloak (development)")]);
        options.DevPersonas.ShouldBeEmpty();
    }

    [Fact]
    public async Task SignInOptions_WhenDevLoginIsOn_ListsThePersonas()
    {
        await using var devFactory = new AccessApiFactory(database.ConnectionString, devLogin: true);
        using var client = devFactory.CreateClient();

        var options = await client.GetFromJsonAsync<SignInOptionsResponse>(new Uri("/api/v1/access/sign-in-options", UriKind.Relative), Cancellation);

        options.ShouldNotBeNull().DevPersonas.Select(p => p.Username).ShouldBe(["admin", "auditor", "delivery", "finance", "readonly", "sales"]);
        options.DevPersonas.ShouldContain(new DevPersonaResponse("sales", "Sam Sales", Roles.Sales));
    }
}
