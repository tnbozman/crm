using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crm.SharedKernel.Time;

/// <summary>
/// The CRM's clock: <paramref name="inner"/> truncated to whole microseconds, the precision PostgreSQL stores in
/// <c>timestamptz</c>. A timestamp an entity holds in memory then equals the one read back from the database.
/// </summary>
public sealed class DatabaseTimeProvider(TimeProvider inner) : TimeProvider
{
    private const long TicksPerMicrosecond = TimeSpan.TicksPerMillisecond / 1000;

    /// <summary>The system clock at database precision.</summary>
    public static new DatabaseTimeProvider System { get; } = new(TimeProvider.System);

    public override DateTimeOffset GetUtcNow()
    {
        var now = inner.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TicksPerMicrosecond));
    }

    public override TimeZoneInfo LocalTimeZone => inner.LocalTimeZone;

    public override long TimestampFrequency => inner.TimestampFrequency;

    public override long GetTimestamp() => inner.GetTimestamp();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        inner.CreateTimer(callback, state, dueTime, period);
}

public static class TimeServiceCollectionExtensions
{
    /// <summary>Registers <see cref="DatabaseTimeProvider.System"/> as the TimeProvider. Call before the modules add theirs.</summary>
    public static IServiceCollection AddCrmClock(this IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(DatabaseTimeProvider.System);
        return services;
    }
}
