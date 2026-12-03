using System.Diagnostics;

namespace Crm.Access.Telemetry;

/// <summary>
/// The Access module's telemetry names (ADR-018): spans come from <see cref="ActivitySource"/> and metrics from a
/// Meter, both named <see cref="Name"/>; log event IDs are <see cref="FirstEventId"/> to <see cref="FirstEventId"/> + 999
/// (docs/observability/event-catalogue.md), allocated by make module-new.
/// </summary>
internal static class AccessTelemetry
{
    public const string Name = "Crm.Access";

    public const int FirstEventId = 2000;

    public static ActivitySource ActivitySource { get; } = new(Name);
}
