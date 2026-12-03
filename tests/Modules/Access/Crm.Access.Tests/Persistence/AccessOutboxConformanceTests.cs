using System.Diagnostics.Metrics;
using Crm.Testing;
using Crm.Testing.Outbox;
using Xunit;

namespace Crm.Access.Tests.Persistence;

/// <summary>The shared outbox, relay and inbox contract (Crm.Testing), run against this module's own DbContext.</summary>
[Trait("Category", TestCategories.Integration)]
public sealed class AccessOutboxConformanceTests(AccessDatabase database) : OutboxConformanceTests, IClassFixture<AccessDatabase>
{
    protected override IOutboxHarness CreateHarness(TimeProvider clock, IMeterFactory meters) => new AccessOutboxHarness(database, clock, meters);
}
