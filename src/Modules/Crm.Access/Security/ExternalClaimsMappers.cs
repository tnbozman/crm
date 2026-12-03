using System.Security.Claims;
using System.Text.Json;
using Crm.Access.Telemetry;
using Crm.SharedKernel.Security;
using Microsoft.Extensions.Logging;

namespace Crm.Access.Security;

/// <summary>Keycloak: the realm's <c>roles</c> claim (crm-realm.json maps realm roles to it), else <c>realm_access.roles</c>.</summary>
internal sealed class KeycloakClaimsMapper(ILogger<KeycloakClaimsMapper> logger) : IExternalClaimsMapper
{
    /// <summary>Roles every Keycloak user has; they mean nothing to the CRM and are not worth a log entry.</summary>
    private static readonly HashSet<string> BuiltInRoles = new(StringComparer.Ordinal) { "offline_access", "uma_authorization" };

    public string Name => "Keycloak";

    public IReadOnlyList<string> MapRoles(string provider, IEnumerable<Claim> claims)
    {
        var all = claims.ToList();
        var values = all.Where(c => c.Type == "roles").Select(c => c.Value).ToList();
        if (values.Count == 0 && all.Find(c => c.Type == "realm_access") is { } realmAccess)
        {
            values = RealmAccessRoles(realmAccess.Value);
        }

        return RoleMapping.ToCrmRoles(
            values.Where(v => !BuiltInRoles.Contains(v) && !v.StartsWith("default-roles-", StringComparison.Ordinal)), provider, logger);
    }

    private static List<string> RealmAccessRoles(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("roles", out var roles) && roles.ValueKind == JsonValueKind.Array
            ? [.. roles.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.String).Select(r => r.GetString()!)]
            : [];
    }
}

/// <summary>Entra ID: app roles in the <c>roles</c> claim. The tenant check joins it in S3.</summary>
internal sealed class EntraClaimsMapper(ILogger<EntraClaimsMapper> logger) : IExternalClaimsMapper
{
    public string Name => "Entra";

    public IReadOnlyList<string> MapRoles(string provider, IEnumerable<Claim> claims) =>
        RoleMapping.ToCrmRoles(claims.Where(c => c.Type == "roles").Select(c => c.Value), provider, logger);
}

internal static class RoleMapping
{
    /// <summary>Matches role names to <see cref="Roles.All"/> ignoring case; logs and drops the rest.</summary>
    public static IReadOnlyList<string> ToCrmRoles(IEnumerable<string> values, string provider, ILogger logger)
    {
        var mapped = new List<string>();
        foreach (var value in values.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (Roles.All.FirstOrDefault(r => string.Equals(r, value, StringComparison.OrdinalIgnoreCase)) is { } role)
            {
                mapped.Add(role);
            }
            else
            {
                AccessLog.UnknownRoleDropped(logger, provider, value);
            }
        }

        return mapped;
    }
}
