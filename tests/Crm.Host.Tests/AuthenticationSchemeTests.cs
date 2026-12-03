using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Crm.Host.Tests;

public sealed class AuthenticationSchemeTests(TestHostFactory factory) : IClassFixture<TestHostFactory>
{
    [Fact]
    public async Task DefaultScheme_IsTheCrmSessionCookie_FromTheAccessModule()
    {
        var schemes = factory.Services.GetRequiredService<IAuthenticationSchemeProvider>();

        var scheme = (await schemes.GetDefaultAuthenticateSchemeAsync()).ShouldNotBeNull();

        scheme.Name.ShouldBe("crm-session");
        scheme.HandlerType.ShouldBe(typeof(CookieAuthenticationHandler));
        (await schemes.GetAllSchemesAsync()).Select(s => s.Name).ShouldNotContain("NoSignIn", "the S0 placeholder scheme is gone");
    }

    [Fact]
    public async Task DevelopmentHost_OffersTheDevcontainerKeycloak_AsAnIdentityProvider()
    {
        var scheme = await factory.Services.GetRequiredService<IAuthenticationSchemeProvider>().GetSchemeAsync("keycloak-oidc");

        scheme.ShouldNotBeNull("appsettings.Development.json configures keycloak-oidc").HandlerType.ShouldBe(typeof(OpenIdConnectHandler));
    }
}
