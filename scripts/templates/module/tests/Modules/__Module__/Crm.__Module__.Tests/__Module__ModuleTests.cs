using Crm.__Module__.Persistence;
using Crm.__Module__.Persistence.Messaging;
using Crm.__Module__.Telemetry;
using Crm.Host.Persistence;
using Crm.Mediator;
using Crm.SharedKernel.Locking;
using Crm.SharedKernel.Modules;
using Crm.SharedKernel.Security;
using Crm.Testing.Modules;
using Crm.Testing.Outbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Crm.__Module__.Tests;

/// <summary>The module's registration (CLAUDE.md, composition and dependency injection) and telemetry names (ADR-018).</summary>
public sealed class __Module__ModuleTests
{
    [Fact]
    public void Module_RegistersEveryServiceByInterface() =>
        ModuleRegistrations.ConcreteRegistrations(ModuleServices(), typeof(__Module__Module).Assembly, allowed: [typeof(__Module__DbContext), typeof(__Module__OutboxRelay), typeof(OutboxMetrics)])
            .ShouldBeEmpty("services are registered by interface; the DbContext is used directly, and the relay and its metrics belong to the relay alone");

    [Fact]
    public void Module_Services_ResolveFromAFreshContainer() =>
        ModuleRegistrations.ResolutionFailures(ModuleServices(), typeof(__Module__Module).Assembly).ShouldBeEmpty();

    [Fact]
    public void Module_ActivitySource_IsNamedCrmDotModule() =>
        __Module__Telemetry.ActivitySource.Name.ShouldBe("Crm.__Module__");

    /// <summary>The module's services, with what the host provides to every module.</summary>
    private static ServiceCollection ModuleServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{ModuleDatabase.ConnectionStringName}"] = "Host=localhost;Database=unused",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMetrics();
        services.AddSingleton<IMessageContext>(new TestMessageContext());
        services.AddSingleton<ICurrentUser>(CurrentUser.Anonymous);
        services.AddSingleton<IDistributedLock>(new PostgresDistributedLock("Host=localhost;Database=unused"));
        new __Module__Module().AddServices(services, configuration);
        return services;
    }
}
