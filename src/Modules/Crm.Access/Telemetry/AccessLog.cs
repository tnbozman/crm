using Microsoft.Extensions.Logging;

namespace Crm.Access.Telemetry;

/// <summary>
/// The Access module's catalogued log events (ADR-018, docs/observability/event-catalogue.md, IDs from AccessTelemetry.FirstEventId).
/// Security events: they carry IDs and provider names only, never names, emails or tokens.
/// </summary>
internal static partial class AccessLog
{
    [LoggerMessage(EventId = 2001, EventName = "crm.access.sign_in_succeeded", Level = LogLevel.Information,
        Message = "User {UserId} signed in through {Idp} ({Protocol})")]
    public static partial void SignInSucceeded(ILogger logger, Guid userId, string idp, string protocol);

    [LoggerMessage(EventId = 2002, EventName = "crm.access.sign_in_failed", Level = LogLevel.Warning,
        Message = "Sign-in through {Idp} ({Protocol}) rejected: {Reason}")]
    public static partial void SignInFailed(ILogger logger, string idp, string protocol, string reason);

    [LoggerMessage(EventId = 2010, EventName = "crm.access.unknown_role_dropped", Level = LogLevel.Warning,
        Message = "Role {Role} from {Idp} is not a CRM role and was dropped")]
    public static partial void UnknownRoleDropped(ILogger logger, string idp, string role);
}
