using Shouldly;
using Xunit;

namespace Crm.Architecture.Tests;

/// <summary>
/// Telemetry conventions every module meets (ADR-018, S1-11): an ActivitySource named after the module library, a block of
/// log event IDs, and catalogued [LoggerMessage] events inside that block. Each rule runs on the shipped modules (must be
/// clean) and on the fixtures (must report exactly the Rogue violation).
/// </summary>
[Trait("Category", "Architecture")]
public sealed class TelemetryConventionTests
{
    [Fact]
    public void EachModule_HasActivitySource_NamedAfterTheModule_AndAnEventIdBlock() =>
        TelemetryRules.TelemetryProblems(ShippedModules.All).ShouldBeEmpty();

    [Fact]
    public void EachModule_HasActivitySource_NamedAfterTheModule_AndAnEventIdBlock_FlagsRogueOnly() =>
        TelemetryRules.TelemetryProblems(FixtureModules.All).ShouldBe(
            ["Fixture.Rogue.Telemetry.RogueTelemetry.ActivitySource is named 'Rogue', expected 'Fixture.Rogue'"]);

    [Fact]
    public void LogEvents_UseLoggerMessage_WithEventIdsInTheModuleBlock() =>
        TelemetryRules.LogEventProblems(ShippedModules.All).ShouldBeEmpty();

    [Fact]
    public void LogEvents_UseLoggerMessage_WithEventIdsInTheModuleBlock_FlagsRogueOnly() =>
        TelemetryRules.LogEventProblems(FixtureModules.All).ShouldBe(
            [
                "Fixture.Rogue.Telemetry.RogueLog.Borrowed has event ID 2001, outside Rogue's block 5000–5999",
                "Fixture.Rogue.Telemetry.RogueLog.Unnamed has event name '', expected 'fixture.rogue.<event>'",
            ],
            ignoreOrder: true);
}
