using Crm.Access.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Security;

public sealed class IdentityProviderRegistrationTests
{
    private static readonly Dictionary<string, string?> Keycloak = new()
    {
        ["Auth:IdentityProviders:0:Name"] = "keycloak-oidc",
        ["Auth:IdentityProviders:0:Protocol"] = "Oidc",
        ["Auth:IdentityProviders:0:Authority"] = "http://localhost:8080/realms/crm",
        ["Auth:IdentityProviders:0:MetadataAddress"] = "http://keycloak:8080/realms/crm/.well-known/openid-configuration",
        ["Auth:IdentityProviders:0:ClientId"] = "crm-web",
        ["Auth:IdentityProviders:0:ClientSecret"] = "crm-web-dev-secret-not-for-production",
        ["Auth:IdentityProviders:0:ClaimsMapper"] = "Keycloak",
    };

    private static readonly Dictionary<string, string?> Entra = new()
    {
        ["Auth:IdentityProviders:0:Name"] = "entra",
        ["Auth:IdentityProviders:0:Protocol"] = "Oidc",
        ["Auth:IdentityProviders:0:Authority"] = "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/v2.0",
        ["Auth:IdentityProviders:0:ClientId"] = "11111111-1111-1111-1111-111111111111",
        ["Auth:IdentityProviders:0:ClientSecret"] = "from-key-vault-in-real-life",
        ["Auth:IdentityProviders:0:ClaimsMapper"] = "Entra",
    };

    [Fact]
    public async Task EachConfiguredProvider_IsAnOpenIdConnectScheme_WithCodeFlowPkceAndStrictValidation()
    {
        using var services = Build(Keycloak, Environments.Development);

        var scheme = await services.GetRequiredService<IAuthenticationSchemeProvider>().GetSchemeAsync("keycloak-oidc");
        scheme.ShouldNotBeNull().HandlerType.ShouldBe(typeof(OpenIdConnectHandler));
        var oidc = services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("keycloak-oidc");
        oidc.Authority.ShouldBe("http://localhost:8080/realms/crm");
        oidc.MetadataAddress.ShouldBe("http://keycloak:8080/realms/crm/.well-known/openid-configuration");
        oidc.ClientId.ShouldBe("crm-web");
        oidc.ResponseType.ShouldBe(OpenIdConnectResponseType.Code);
        oidc.ResponseMode.ShouldBe(OpenIdConnectResponseMode.Query);
        oidc.UsePkce.ShouldBeTrue();
        oidc.SaveTokens.ShouldBeFalse("the CRM keeps no IdP tokens");
        oidc.MapInboundClaims.ShouldBeFalse("claims keep their protocol names (sub, roles)");
        oidc.ProtocolValidator.RequireNonce.ShouldBeTrue();
        oidc.TokenValidationParameters.ValidateIssuer.ShouldBeTrue();
        oidc.TokenValidationParameters.ValidIssuer.ShouldBe("http://localhost:8080/realms/crm");
        oidc.TokenValidationParameters.ValidateAudience.ShouldBeTrue();
        oidc.TokenValidationParameters.ValidAudience.ShouldBe("crm-web");
        oidc.SignInScheme.ShouldBe(AccessAuthentication.CookieScheme);
        oidc.CallbackPath.Value.ShouldBe("/signin-oidc/keycloak-oidc", "each provider has its own callback path");
        oidc.SignedOutCallbackPath.Value.ShouldBe("/signout-callback-oidc/keycloak-oidc");
        oidc.RequireHttpsMetadata.ShouldBeFalse("Development's Keycloak serves plain HTTP");
        oidc.EventsType.ShouldBe(typeof(OidcSignInEvents));
        oidc.Scope.ShouldBe(["openid", "profile", "email"], ignoreOrder: true);
    }

    [Fact]
    public void HttpsMetadata_IsRequired_OutsideDevelopment()
    {
        using var services = Build(Entra, Environments.Production);

        services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("entra").RequireHttpsMetadata.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Authority", null, "Authority")]
    [InlineData("Authority", "not a url", "Authority")]
    [InlineData("ClientId", null, "ClientId")]
    [InlineData("ClientSecret", null, "ClientSecret")]
    [InlineData("ClaimsMapper", "Unknown", "ClaimsMapper")]
    [InlineData("Protocol", "WsFederation", "Protocol")]
    public void IdentityProviderOptions_AreValidatedAtStartup(string key, string? value, string expectedMention)
    {
        var settings = new Dictionary<string, string?>(Entra) { [$"Auth:IdentityProviders:0:{key}"] = value };
        using var services = Build(settings, Environments.Production);

        var error = Should.Throw<OptionsValidationException>(() => services.GetRequiredService<IOptions<AuthOptions>>().Value);

        error.Message.ShouldContain(expectedMention);
    }

    [Fact]
    public void HttpAuthority_IsRejected_OutsideDevelopment()
    {
        var settings = new Dictionary<string, string?>(Entra) { ["Auth:IdentityProviders:0:Authority"] = "http://login.example/v2.0" };
        using var services = Build(settings, Environments.Production);

        Should.Throw<OptionsValidationException>(() => services.GetRequiredService<IOptions<AuthOptions>>().Value)
            .Message.ShouldContain("HTTPS");
    }

    [Fact]
    public void KeycloakProvider_IsRejected_OutsideDevelopment()
    {
        var settings = new Dictionary<string, string?>(Keycloak)
        {
            ["Auth:IdentityProviders:0:Authority"] = "https://keycloak.example/realms/crm",
            ["Auth:IdentityProviders:0:MetadataAddress"] = null,
        };
        using var services = Build(settings, Environments.Production);

        Should.Throw<OptionsValidationException>(() => services.GetRequiredService<IOptions<AuthOptions>>().Value)
            .Message.ShouldContain("Development");
    }

    [Fact]
    public void DuplicateProviderNames_AreRejected()
    {
        var settings = new Dictionary<string, string?>(Entra);
        foreach (var (key, value) in Entra)
        {
            settings[key.Replace(":0:", ":1:", StringComparison.Ordinal)] = value;
        }

        using var services = Build(settings, Environments.Production);

        Should.Throw<OptionsValidationException>(() => services.GetRequiredService<IOptions<AuthOptions>>().Value)
            .Message.ShouldContain("unique");
    }

    [Fact]
    public void AuthOptions_AreValidatedOnStart()
    {
        using var services = Build(Entra, Environments.Production);

        services.GetServices<IStartupValidator>().ShouldNotBeEmpty("AddOptions<AuthOptions>().ValidateOnStart() registers a startup validator");
    }

    private static ServiceProvider Build(Dictionary<string, string?> settings, string environment)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>(settings) { ["ConnectionStrings:Crm"] = "Host=unused;Database=unused" })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environment });
        new AccessModule().AddServices(services, configuration);
        return services.BuildServiceProvider();
    }
}
