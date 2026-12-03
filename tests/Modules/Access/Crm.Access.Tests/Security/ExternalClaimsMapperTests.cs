using System.Security.Claims;
using Crm.Access.Security;
using Crm.SharedKernel.Security;
using Crm.Testing.Logging;
using Microsoft.Extensions.Logging;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Security;

public sealed class ExternalClaimsMapperTests : IDisposable
{
    private readonly CapturingLoggerProvider logs = new();
    private readonly ILoggerFactory loggerFactory;

    public ExternalClaimsMapperTests() => loggerFactory = LoggerFactory.Create(b => b.AddProvider(logs));

    public void Dispose() => loggerFactory.Dispose();

    [Fact]
    public void KeycloakMapper_MapsRolesClaim_ToCrmRoles_IgnoringCase()
    {
        var roles = new KeycloakClaimsMapper(Logger<KeycloakClaimsMapper>())
            .MapRoles("keycloak-oidc", [new Claim("roles", "sales"), new Claim("roles", "Auditor")]);

        roles.ShouldBe([Roles.Auditor, Roles.Sales], ignoreOrder: true);
    }

    [Fact]
    public void KeycloakMapper_MapsRealmAccessRoles_WhenTheRolesClaimIsAbsent()
    {
        var realmAccess = new Claim("realm_access", """{"roles":["Finance","offline_access"]}""", "JSON");

        var roles = new KeycloakClaimsMapper(Logger<KeycloakClaimsMapper>()).MapRoles("keycloak-oidc", [realmAccess]);

        roles.ShouldBe([Roles.Finance]);
    }

    [Fact]
    public void EntraMapper_MapsAppRolesClaim_ToCrmRoles()
    {
        var roles = new EntraClaimsMapper(Logger<EntraClaimsMapper>())
            .MapRoles("entra", [new Claim("roles", "Admin"), new Claim("roles", "ReadOnly")]);

        roles.ShouldBe([Roles.Admin, Roles.ReadOnly], ignoreOrder: true);
    }

    [Fact]
    public void Mappers_DropUnknownRoles_AndLogThemAsSecurityEvents()
    {
        IExternalClaimsMapper[] mappers = [new KeycloakClaimsMapper(Logger<KeycloakClaimsMapper>()), new EntraClaimsMapper(Logger<EntraClaimsMapper>())];

        foreach (var mapper in mappers)
        {
            mapper.MapRoles("some-idp", [new Claim("roles", "GlobalAdministrator"), new Claim("roles", "Sales")]).ShouldBe([Roles.Sales]);
        }

        var dropped = logs.Entries.Where(e => e.EventId is { Id: 2010, Name: "crm.access.unknown_role_dropped" }).ToList();
        dropped.Count.ShouldBe(2);
        dropped.ShouldAllBe(e => e.Level == LogLevel.Warning && e.Line.Contains("GlobalAdministrator") && e.Line.Contains("some-idp"));
    }

    [Fact]
    public void Mappers_IgnoreKeycloakDefaultRoles_WithoutLogging()
    {
        var realmAccess = new Claim("realm_access", """{"roles":["default-roles-crm","offline_access","uma_authorization"]}""", "JSON");

        new KeycloakClaimsMapper(Logger<KeycloakClaimsMapper>()).MapRoles("keycloak-oidc", [realmAccess]).ShouldBeEmpty();
        logs.Entries.ShouldBeEmpty();
    }

    private ILogger<T> Logger<T>() => loggerFactory.CreateLogger<T>();
}
