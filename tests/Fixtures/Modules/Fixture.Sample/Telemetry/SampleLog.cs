using Microsoft.Extensions.Logging;

namespace Fixture.Sample.Telemetry;

internal static partial class SampleLog
{
    [LoggerMessage(EventId = 4001, EventName = "fixture.sample.summary_read", Level = LogLevel.Debug, Message = "Summary {Id} read")]
    public static partial void SummaryRead(ILogger logger, Guid id);
}
