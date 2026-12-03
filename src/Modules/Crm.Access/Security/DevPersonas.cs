using Crm.SharedKernel.Security;

namespace Crm.Access.Security;

/// <summary>A synthetic Development persona: the same person, name and role as in the Keycloak realm.</summary>
internal sealed record DevPersona(string Username, string DisplayName, string Role)
{
    public string Email => $"{Username}@crm.example";
}

/// <summary>
/// The personas dev login offers (S1-7). They match <c>.devcontainer/keycloak/crm-realm.json</c> (tested), so a developer
/// signs in as the same user offline or through Keycloak's OIDC flow. Synthetic people only; public by design.
/// </summary>
internal static class DevPersonas
{
    /// <summary>The scheme-like provider name recorded on dev-login users.</summary>
    public const string Provider = "dev-login";

    /// <summary>The issuer recorded on dev-login users' external logins; no real IdP uses it.</summary>
    public const string Issuer = "urn:crm:dev-login";

    public const string Protocol = "DevLogin";

    public static IReadOnlyList<DevPersona> All { get; } =
    [
        new("admin", "Ada Admin", Roles.Admin),
        new("auditor", "Avery Auditor", Roles.Auditor),
        new("delivery", "Dana Delivery", Roles.Delivery),
        new("finance", "Fin Finance", Roles.Finance),
        new("readonly", "Reese Readonly", Roles.ReadOnly),
        new("sales", "Sam Sales", Roles.Sales),
    ];

    public static DevPersona? Find(string username) =>
        All.FirstOrDefault(p => string.Equals(p.Username, username, StringComparison.Ordinal));
}
