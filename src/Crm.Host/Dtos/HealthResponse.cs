using System.Text.Json.Serialization;

namespace Crm.Host.Dtos;

/// <summary>Response of <c>GET /api/v1/health</c>. <see cref="Commit"/> is sent only to a signed-in user (S2A-5).</summary>
public sealed record HealthResponse(
    string Status,
    string Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Commit = null);
