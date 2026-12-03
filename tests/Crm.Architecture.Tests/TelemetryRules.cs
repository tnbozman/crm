using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.Logging;

namespace Crm.Architecture.Tests;

/// <summary>
/// Telemetry conventions (ADR-018). A module library Crm.X has a static class Crm.X.Telemetry.XTelemetry with
/// <c>Name</c> (the library name, also its Meter's name), an <c>ActivitySource</c> of that name, and <c>FirstEventId</c>,
/// the start of its block of 1000 log event IDs. Each rule returns the violations it finds, one string per violation.
/// </summary>
internal static class TelemetryRules
{
    /// <summary>0–1999 belong to the host, shared kernel and mediator; modules get blocks from 2000.</summary>
    private const int FirstModuleEventId = 2000;

    private const int BlockSize = 1000;

    private const BindingFlags Statics = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

    public static IReadOnlyList<string> TelemetryProblems(IReadOnlyList<ModuleUnderTest> modules)
    {
        var problems = new List<string>();
        var blocks = new Dictionary<int, string>();

        foreach (var module in modules)
        {
            var library = LibraryName(module);
            var type = TelemetryType(module);
            if (type is null)
            {
                problems.Add($"{module.Name} has no {TelemetryTypeName(module)}");
                continue;
            }

            if (type.GetField("Name", Statics)?.GetRawConstantValue() as string != library)
            {
                problems.Add($"{type.FullName}.Name is not the constant '{library}'");
            }

            var source = type.GetProperty("ActivitySource", Statics)?.GetValue(null) as ActivitySource
                ?? type.GetField("ActivitySource", Statics)?.GetValue(null) as ActivitySource;
            if (source is null)
            {
                problems.Add($"{type.FullName} has no static ActivitySource");
            }
            else if (source.Name != library)
            {
                problems.Add($"{type.FullName}.ActivitySource is named '{source.Name}', expected '{library}'");
            }

            var first = FirstEventId(type);
            if (first is not int start || start < FirstModuleEventId || start % BlockSize != 0)
            {
                problems.Add($"{type.FullName}.FirstEventId is not a constant multiple of {BlockSize} from {FirstModuleEventId}");
            }
            else if (!blocks.TryAdd(start, module.Name))
            {
                problems.Add($"{module.Name} and {blocks[start]} share the event ID block from {start}");
            }
        }

        return problems;
    }

    public static IReadOnlyList<string> LogEventProblems(IReadOnlyList<ModuleUnderTest> modules)
    {
        var problems = new List<string>();

        foreach (var module in modules)
        {
            var prefix = LibraryName(module).ToLowerInvariant() + ".";
            var first = TelemetryType(module) is { } type ? FirstEventId(type) : null;
            var seen = new Dictionary<int, string>();

            foreach (var (method, attribute) in LoggerMessages(module.Implementation))
            {
                var where = $"{method.DeclaringType!.FullName}.{method.Name}";
                if (first is not int start)
                {
                    problems.Add($"{where} is in {module.Name}, which has no event ID block");
                }
                else if (attribute.EventId < start || attribute.EventId >= start + BlockSize)
                {
                    problems.Add($"{where} has event ID {attribute.EventId}, outside {module.Name}'s block {start}–{start + BlockSize - 1}");
                }

                if (attribute.EventName is not { } name || !name.StartsWith(prefix, StringComparison.Ordinal) || name.Length == prefix.Length)
                {
                    problems.Add($"{where} has event name '{attribute.EventName}', expected '{prefix}<event>'");
                }

                if (!seen.TryAdd(attribute.EventId, where))
                {
                    problems.Add($"{where} reuses event ID {attribute.EventId} of {seen[attribute.EventId]}");
                }
            }
        }

        return problems;
    }

    private static string LibraryName(ModuleUnderTest module) => module.Implementation.GetName().Name!;

    private static string TelemetryTypeName(ModuleUnderTest module) => $"{LibraryName(module)}.Telemetry.{module.Name}Telemetry";

    private static Type? TelemetryType(ModuleUnderTest module) => module.Implementation.GetType(TelemetryTypeName(module));

    private static int? FirstEventId(Type telemetry) => telemetry.GetField("FirstEventId", Statics)?.GetRawConstantValue() as int?;

    private static IEnumerable<(MethodInfo Method, LoggerMessageAttribute Attribute)> LoggerMessages(Assembly assembly) =>
        assembly.GetTypes()
            .SelectMany(t => t.GetMethods(Statics | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Select(m => (Method: m, Attribute: m.GetCustomAttribute<LoggerMessageAttribute>()))
            .Where(x => x.Attribute is not null)
            .Select(x => (x.Method, x.Attribute!))
            .OrderBy(x => x.Method.DeclaringType!.FullName, StringComparer.Ordinal)
            .ThenBy(x => x.Method.Name, StringComparer.Ordinal);
}
