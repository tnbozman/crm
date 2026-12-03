using System.ComponentModel.DataAnnotations;

namespace Crm.Access.Security;

/// <summary>The <c>Auth</c> configuration section: the allow-list of identity providers (architecture §6, ADR-004).</summary>
internal sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public List<IdentityProviderOptions> IdentityProviders { get; init; } = [];

    public IdentityProviderOptions? Find(string name) =>
        IdentityProviders.Find(p => string.Equals(p.Name, name, StringComparison.Ordinal));
}

/// <summary>One allowed identity provider. Production configures only Entra ID; Keycloak exists only in Development.</summary>
internal sealed class IdentityProviderOptions
{
    /// <summary>The authentication scheme name, also recorded on each external login (for example keycloak-oidc).</summary>
    [Required]
    public string Name { get; init; } = string.Empty;

    /// <summary>Oidc now; Saml2 in S2B.</summary>
    [Required]
    public string Protocol { get; init; } = string.Empty;

    /// <summary>The issuer, which is also the OIDC authority (discovery at /.well-known/openid-configuration).</summary>
    [Required]
    public string Authority { get; init; } = string.Empty;

    [Required]
    public string ClientId { get; init; } = string.Empty;

    /// <summary>From user-secrets, the environment or Key Vault; never in a committed file except the published dev value.</summary>
    public string? ClientSecret { get; init; }

    /// <summary>The <see cref="IExternalClaimsMapper.Name"/> that maps this provider's claims (Keycloak, Entra).</summary>
    [Required]
    public string ClaimsMapper { get; init; } = string.Empty;

    /// <summary>True when <paramref name="issuer"/> is this provider's issuer (a trailing slash is ignored).</summary>
    public bool IsIssuer(string issuer) =>
        string.Equals(issuer.TrimEnd('/'), Authority.TrimEnd('/'), StringComparison.Ordinal);
}
