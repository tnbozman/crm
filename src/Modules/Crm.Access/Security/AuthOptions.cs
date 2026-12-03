namespace Crm.Access.Security;

/// <summary>The <c>Auth</c> configuration section: the allow-list of identity providers (architecture §6, ADR-004).</summary>
/// <remarks>Validated at startup by <see cref="AuthOptionsValidator"/>.</remarks>
internal sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public List<IdentityProviderOptions> IdentityProviders { get; init; } = [];

    /// <summary>The offline Development sign-in as a persona (S1-7). Startup fails if it is enabled anywhere else.</summary>
    public DevLoginOptions DevLogin { get; init; } = new();

    /// <summary>The CRM session cookie's lifetime rules.</summary>
    public SessionOptions Session { get; init; } = new();

    public IdentityProviderOptions? Find(string name) =>
        IdentityProviders.Find(p => string.Equals(p.Name, name, StringComparison.Ordinal));
}

/// <summary>One allowed identity provider. Production configures only Entra ID; Keycloak exists only in Development.</summary>
internal sealed class IdentityProviderOptions
{
    public const string Oidc = "Oidc";

    /// <summary>The authentication scheme name, also recorded on each external login (for example keycloak-oidc).</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The label on the sign-in page (for example "Microsoft"). Defaults to <see cref="Name"/>.</summary>
    public string? DisplayName { get; init; }

    /// <summary>Oidc now; Saml2 in S2B.</summary>
    public string Protocol { get; init; } = string.Empty;

    /// <summary>The issuer, which is also the OIDC authority (discovery at /.well-known/openid-configuration).</summary>
    public string Authority { get; init; } = string.Empty;

    /// <summary>
    /// Optional discovery document address, when the app reaches the provider by another host name than the browser
    /// (the devcontainer's keycloak:8080, docs/environment.md §2a). The issuer is still <see cref="Authority"/>.
    /// </summary>
    public string? MetadataAddress { get; init; }

    public string ClientId { get; init; } = string.Empty;

    /// <summary>From user-secrets, the environment or Key Vault; never in a committed file except the published dev value.</summary>
    public string? ClientSecret { get; init; }

    /// <summary>The <see cref="IExternalClaimsMapper.Name"/> that maps this provider's claims (Keycloak, Entra).</summary>
    public string ClaimsMapper { get; init; } = string.Empty;

    /// <summary>True when <paramref name="issuer"/> is this provider's issuer (a trailing slash is ignored).</summary>
    public bool IsIssuer(string issuer) =>
        string.Equals(issuer.TrimEnd('/'), Authority.TrimEnd('/'), StringComparison.Ordinal);
}

/// <summary><c>Auth:Session</c>: when an unused CRM session ends (NIST 800-171 3.1.11).</summary>
internal sealed class SessionOptions
{
    public static readonly TimeSpan MinimumIdleTimeout = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MaximumIdleTimeout = TimeSpan.FromHours(8);

    /// <summary>
    /// The session ends after this long with no request. Every authenticated request renews it. Default 15 minutes,
    /// confirmed by the business owner on 2026-12-03 (S1-9b).
    /// </summary>
    public TimeSpan IdleTimeout { get; init; } = TimeSpan.FromMinutes(15);
}

/// <summary><c>Auth:DevLogin</c>: off unless a Development launch profile turns it on.</summary>
internal sealed class DevLoginOptions
{
    public bool Enabled { get; init; }
}
