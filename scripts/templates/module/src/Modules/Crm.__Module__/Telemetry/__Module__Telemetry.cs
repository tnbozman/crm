using System.Diagnostics;

namespace Crm.__Module__.Telemetry;

/// <summary>
/// The __Module__ module's telemetry names (ADR-018): spans come from <see cref="ActivitySource"/> and metrics from a
/// Meter, both named <see cref="Name"/>; log event IDs are <see cref="FirstEventId"/> to <see cref="FirstEventId"/> + 999
/// (docs/observability/event-catalogue.md), allocated by make module-new.
/// </summary>
internal static class __Module__Telemetry
{
    public const string Name = "Crm.__Module__";

    public const int FirstEventId = __EventBase__;

    public static ActivitySource ActivitySource { get; } = new(Name);
}
