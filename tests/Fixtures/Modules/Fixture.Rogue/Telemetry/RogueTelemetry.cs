using System.Diagnostics;

namespace Fixture.Rogue.Telemetry;

internal static class RogueTelemetry
{
    public const string Name = "Fixture.Rogue";

    public const int FirstEventId = 5000;

    /// <summary>Violation: the ActivitySource is not named after the module library.</summary>
    public static ActivitySource ActivitySource { get; } = new("Rogue");
}
