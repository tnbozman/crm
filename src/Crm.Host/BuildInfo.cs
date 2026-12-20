using System.Reflection;

namespace Crm.Host;

/// <summary>
/// The release version and commit stamped by the build (S2A-5): <c>make publish VERSION=1.2.3</c> sets the version, and
/// the SDK appends the commit to the informational version (<c>1.2.3+&lt;sha&gt;</c>).
/// </summary>
internal static class BuildInfo
{
    private static readonly string InformationalVersion =
        typeof(BuildInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

    public static string Version { get; } = InformationalVersion.Split('+')[0];

    public static string Commit { get; } =
        InformationalVersion.Contains('+', StringComparison.Ordinal) ? InformationalVersion.Split('+')[1] : "unknown";
}
