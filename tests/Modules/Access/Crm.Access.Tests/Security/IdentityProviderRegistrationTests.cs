using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Crm.Access.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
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

    [Theory]
    [InlineData("crm-web", true)]
    [InlineData("someone-else", false)]
    public async Task IdTokenWithWrongAudience_IsRejected(string audience, bool valid)
    {
        using var services = Build(Keycloak, Environments.Development);
        var oidc = services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("keycloak-oidc");
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa);
        var parameters = oidc.TokenValidationParameters.Clone();
        parameters.IssuerSigningKey = key;

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(IdToken(key, audience, nonce: "n-1"), parameters);

        result.IsValid.ShouldBe(valid);
        if (!valid)
        {
            result.Exception.ShouldBeOfType<SecurityTokenInvalidAudienceException>();
        }
    }

    [Fact]
    public void IdTokenWithWrongNonce_IsRejected()
    {
        using var services = Build(Keycloak, Environments.Development);
        var oidc = services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("keycloak-oidc");
        using var rsa = RSA.Create(2048);
        var idToken = IdToken(new RsaSecurityKey(rsa), "crm-web", nonce: "replayed-nonce");
        var context = new OpenIdConnectProtocolValidationContext
        {
            ClientId = "crm-web",
            Nonce = "this-sign-in's-nonce",
            ProtocolMessage = new OpenIdConnectMessage { IdToken = idToken, AccessToken = "opaque-access-token" },
            ValidatedIdToken = new JwtSecurityToken(idToken),
        };

        Should.Throw<OpenIdConnectProtocolInvalidNonceException>(() => oidc.ProtocolValidator.ValidateTokenResponse(context));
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

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Test-Prod")]
    public void DevLogin_InAnyOtherEnvironment_FailsStartupValidation(string environment)
    {
        var settings = new Dictionary<string, string?>(Entra) { ["Auth:DevLogin:Enabled"] = "true" };
        using var services = Build(settings, environment);

        Should.Throw<OptionsValidationException>(() => services.GetRequiredService<IOptions<AuthOptions>>().Value)
            .Message.ShouldContain("DevLogin");
    }

    [Fact]
    public void DevLogin_InDevelopment_IsAllowed()
    {
        var settings = new Dictionary<string, string?>(Keycloak) { ["Auth:DevLogin:Enabled"] = "true" };
        using var services = Build(settings, Environments.Development);

        services.GetRequiredService<IOptions<AuthOptions>>().Value.DevLogin.Enabled.ShouldBeTrue();
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-00:05:00")]
    [InlineData("08:00:01")]
    public void SessionIdleTimeout_OutsideOneMinuteToEightHours_FailsStartupValidation(string idleTimeout)
    {
        var settings = new Dictionary<string, string?>(Entra) { ["Auth:Session:IdleTimeout"] = idleTimeout };
        using var services = Build(settings, Environments.Production);

        Should.Throw<OptionsValidationException>(() => services.GetRequiredService<IOptions<AuthOptions>>().Value)
            .Message.ShouldContain("IdleTimeout");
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

    private static string IdToken(SecurityKey key, string audience, string nonce)
    {
        var now = DateTime.UnixEpoch.AddSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "http://localhost:8080/realms/crm",
            Audience = audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(5),
            Claims = new Dictionary<string, object> { ["sub"] = "subject-1", ["nonce"] = nonce },
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256),
        });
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
