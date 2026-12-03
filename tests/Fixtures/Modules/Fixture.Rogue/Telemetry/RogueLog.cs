using Microsoft.Extensions.Logging;

namespace Fixture.Rogue.Telemetry;

internal static partial class RogueLog
{
    [LoggerMessage(EventId = 5001, EventName = "fixture.rogue.changed", Level = LogLevel.Information, Message = "Rogue {Id} changed")]
    public static partial void Changed(ILogger logger, Guid id);

    /// <summary>Violation: an event ID from another module's block.</summary>
    [LoggerMessage(EventId = 2001, EventName = "fixture.rogue.borrowed", Level = LogLevel.Information, Message = "Borrowed {Id}")]
    public static partial void Borrowed(ILogger logger, Guid id);

    /// <summary>Violation: no catalogue name.</summary>
    [LoggerMessage(EventId = 5002, Level = LogLevel.Information, Message = "Unnamed {Id}")]
    public static partial void Unnamed(ILogger logger, Guid id);
}
