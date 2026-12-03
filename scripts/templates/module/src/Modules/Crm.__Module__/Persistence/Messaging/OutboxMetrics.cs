using System.Diagnostics.Metrics;
using Crm.__Module__.Telemetry;

namespace Crm.__Module__.Persistence.Messaging;

/// <summary>
/// The outbox relay's metrics, on the module's Meter (ADR-018). <c>outbox.lag</c> is the age of the oldest message still
/// waiting to be published, recorded after each relay pass: a growing lag means the relay is stuck or subscribers fail.
/// Generated; keep in step with the template.
/// </summary>
internal sealed class OutboxMetrics
{
    private readonly Gauge<double> lag;

    public OutboxMetrics(IMeterFactory meters)
    {
        ArgumentNullException.ThrowIfNull(meters);
        lag = meters.Create(__Module__Telemetry.Name).CreateGauge<double>(
            "outbox.lag", unit: "s", description: "Age of the oldest message waiting in the outbox; 0 when none waits.");
    }

    public void RecordLag(TimeSpan age) => lag.Record(age.TotalSeconds);
}
