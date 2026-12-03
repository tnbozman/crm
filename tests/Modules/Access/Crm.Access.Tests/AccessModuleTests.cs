using Crm.Access.Persistence;
using Crm.Access.Persistence.Messaging;
using Crm.Access.Security;
using Crm.Access.Telemetry;
using Crm.Testing.Modules;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests;

/// <summary>The module's registration (CLAUDE.md, composition and dependency injection) and telemetry names (ADR-018).</summary>
public sealed class AccessModuleTests
{
    private const string UnusedDatabase = "Host=localhost;Database=unused";

    /// <summary>
    /// Resolved as themselves: the DbContext (services use it directly), the relay and its metrics (the relay's alone)
    /// and the OIDC events (the handler resolves its EventsType).
    /// </summary>
    private static readonly Type[] ConcreteByDesign =
        [typeof(AccessDbContext), typeof(AccessOutboxRelay), typeof(OutboxMetrics), typeof(OidcSignInEvents)];

    [Fact]
    public void Module_RegistersEveryServiceByInterface() =>
        ModuleRegistrations.ConcreteRegistrations(AccessServices.Compose(UnusedDatabase, []), typeof(AccessModule).Assembly, ConcreteByDesign)
            .ShouldBeEmpty("services are registered by interface");

    [Fact]
    public void Module_Services_ResolveFromAFreshContainer() =>
        ModuleRegistrations.ResolutionFailures(AccessServices.Compose(UnusedDatabase, []), typeof(AccessModule).Assembly).ShouldBeEmpty();

    [Fact]
    public void Module_ActivitySource_IsNamedCrmDotModule() =>
        AccessTelemetry.ActivitySource.Name.ShouldBe("Crm.Access");
}
