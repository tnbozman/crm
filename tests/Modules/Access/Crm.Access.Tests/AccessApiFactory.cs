using Crm.SharedKernel.Modules;
using Crm.Testing;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crm.Access.Tests;

/// <summary>
/// The real host, with the Access module's connection string pointing at a test database and keycloak-oidc configured as
/// in Development. The provider's discovery document is static, so a challenge needs no running Keycloak.
/// </summary>
public sealed class AccessApiFactory(string connectionString, bool devLogin = false, TimeProvider? clock = null, string? idleTimeout = null)
    : TestWebAppFactory<Program>
{
    public const string Provider = "keycloak-oidc";
    public const string Authority = "http://localhost:8080/realms/crm";
    public const string AuthorizationEndpoint = Authority + "/protocol/openid-connect/auth";
    public const string EndSessionEndpoint = Authority + "/protocol/openid-connect/logout";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (idleTimeout is not null)
        {
            builder.UseSetting("Auth:Session:IdleTimeout", idleTimeout);
        }

        builder
            .UseSetting($"ConnectionStrings:{ModuleDatabase.ConnectionStringName}", connectionString)
            .UseSetting("Auth:IdentityProviders:0:Name", Provider)
            .UseSetting("Auth:IdentityProviders:0:Protocol", "Oidc")
            .UseSetting("Auth:IdentityProviders:0:Authority", Authority)
            .UseSetting("Auth:IdentityProviders:0:ClientId", "crm-web")
            .UseSetting("Auth:IdentityProviders:0:ClientSecret", "test-only-secret")
            .UseSetting("Auth:IdentityProviders:0:ClaimsMapper", "Keycloak")
            .UseSetting("Auth:IdentityProviders:0:DisplayName", "Keycloak (development)")
            .UseSetting("Auth:DevLogin:Enabled", devLogin ? "true" : "false")
            .ConfigureTestServices(services =>
            {
                services.Configure<OpenIdConnectOptions>(Provider, oidc =>
                    oidc.Configuration = new OpenIdConnectConfiguration
                    {
                        Issuer = Authority,
                        AuthorizationEndpoint = AuthorizationEndpoint,
                        EndSessionEndpoint = EndSessionEndpoint,
                    });
                if (clock is not null)
                {
                    services.AddSingleton(clock);
                }
            });
    }
}
