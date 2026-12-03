using Microsoft.Extensions.Logging;

namespace Crm.__Module__.Telemetry;

/// <summary>
/// The outbox relay's catalogued log events (ADR-018): the last block of the module's event IDs, from + 900.
/// Generated; keep in step with the template. They carry message IDs and types only, never payloads.
/// </summary>
internal static partial class __Module__OutboxLog
{
    [LoggerMessage(EventId = __Module__Telemetry.FirstEventId + 900, EventName = "crm.__module__.outbox_published", Level = LogLevel.Debug,
        Message = "Outbox relay __Module__ published {MessageId} ({MessageType})")]
    public static partial void Published(ILogger logger, Guid messageId, string messageType);

    [LoggerMessage(EventId = __Module__Telemetry.FirstEventId + 901, EventName = "crm.__module__.outbox_publish_failed", Level = LogLevel.Warning,
        Message = "Outbox relay __Module__ failed to publish {MessageId} ({MessageType}), attempt {Attempts}; dead-lettered: {DeadLettered}")]
    public static partial void PublishFailed(ILogger logger, Exception error, Guid messageId, string messageType, int attempts, bool deadLettered);

    [LoggerMessage(EventId = __Module__Telemetry.FirstEventId + 902, EventName = "crm.__module__.outbox_relay_failed", Level = LogLevel.Error,
        Message = "Outbox relay __Module__ failed; retrying")]
    public static partial void RelayFailed(ILogger logger, Exception error);
}
