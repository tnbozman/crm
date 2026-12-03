using Microsoft.Extensions.Logging;

namespace Crm.Access.Telemetry;

/// <summary>
/// The outbox relay's catalogued log events (ADR-018): the last block of the module's event IDs, from + 900.
/// Generated; keep in step with the template. They carry message IDs and types only, never payloads.
/// </summary>
internal static partial class AccessOutboxLog
{
    [LoggerMessage(EventId = AccessTelemetry.FirstEventId + 900, EventName = "crm.access.outbox_published", Level = LogLevel.Debug,
        Message = "Outbox relay Access published {MessageId} ({MessageType})")]
    public static partial void Published(ILogger logger, Guid messageId, string messageType);

    [LoggerMessage(EventId = AccessTelemetry.FirstEventId + 901, EventName = "crm.access.outbox_publish_failed", Level = LogLevel.Warning,
        Message = "Outbox relay Access failed to publish {MessageId} ({MessageType}), attempt {Attempts}; dead-lettered: {DeadLettered}")]
    public static partial void PublishFailed(ILogger logger, Exception error, Guid messageId, string messageType, int attempts, bool deadLettered);

    [LoggerMessage(EventId = AccessTelemetry.FirstEventId + 902, EventName = "crm.access.outbox_relay_failed", Level = LogLevel.Error,
        Message = "Outbox relay Access failed; retrying")]
    public static partial void RelayFailed(ILogger logger, Exception error);
}
