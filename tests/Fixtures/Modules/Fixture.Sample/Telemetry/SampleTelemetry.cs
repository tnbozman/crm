using System.Diagnostics;

namespace Fixture.Sample.Telemetry;

/// <summary>Follows the telemetry conventions (ADR-018).</summary>
internal static class SampleTelemetry
{
    public const string Name = "Fixture.Sample";

    public const int FirstEventId = 4000;

    public static ActivitySource ActivitySource { get; } = new(Name);
}
