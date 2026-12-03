using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Crm.Access.Security;

/// <summary>
/// Startup validation of the identity provider allow-list (ADR-004, CLAUDE.md security rules): every provider is complete,
/// names are unique, and outside Development every authority is HTTPS, no Keycloak provider is configured and dev login is off.
/// </summary>
internal sealed class AuthOptionsValidator(IHostEnvironment environment, IEnumerable<IExternalClaimsMapper> mappers)
    : IValidateOptions<AuthOptions>
{
    public ValidateOptionsResult Validate(string? name, AuthOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var known = mappers.Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
        var development = environment.IsDevelopment();
        var failures = new List<string>();

        for (var i = 0; i < options.IdentityProviders.Count; i++)
        {
            var provider = options.IdentityProviders[i];
            var at = $"Auth:IdentityProviders:{i}";
            Check(!string.IsNullOrWhiteSpace(provider.Name), $"{at}:Name is required.");
            Check(provider.Protocol == IdentityProviderOptions.Oidc, $"{at}:Protocol must be {IdentityProviderOptions.Oidc}.");
            Check(IsAbsoluteHttp(provider.Authority), $"{at}:Authority must be an absolute http(s) URL.");
            Check(provider.MetadataAddress is null || IsAbsoluteHttp(provider.MetadataAddress), $"{at}:MetadataAddress must be an absolute http(s) URL.");
            Check(!string.IsNullOrWhiteSpace(provider.ClientId), $"{at}:ClientId is required.");
            Check(!string.IsNullOrWhiteSpace(provider.ClientSecret), $"{at}:ClientSecret is required (user-secrets, environment or Key Vault).");
            Check(known.Contains(provider.ClaimsMapper), $"{at}:ClaimsMapper must be one of {string.Join(", ", known.Order(StringComparer.Ordinal))}.");

            if (!development)
            {
                Check(IsHttps(provider.Authority) && (provider.MetadataAddress is null || IsHttps(provider.MetadataAddress)),
                    $"{at}: identity provider addresses must use HTTPS outside Development.");
                Check(provider.ClaimsMapper != "Keycloak", $"{at}: the Keycloak identity provider exists only in Development.");
            }
        }

        var idle = options.Session.IdleTimeout;
        if (idle < SessionOptions.MinimumIdleTimeout || idle > SessionOptions.MaximumIdleTimeout)
        {
            failures.Add($"Auth:Session:IdleTimeout must be between {SessionOptions.MinimumIdleTimeout} and {SessionOptions.MaximumIdleTimeout}, not {idle}.");
        }

        if (options.DevLogin.Enabled && !development)
        {
            failures.Add($"Auth:DevLogin:Enabled is allowed only in Development, not {environment.EnvironmentName}.");
        }

        foreach (var duplicate in options.IdentityProviders.GroupBy(p => p.Name, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            failures.Add($"Auth:IdentityProviders: provider names must be unique; {duplicate.Key} appears {duplicate.Count()} times.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);

        void Check(bool condition, string failure)
        {
            if (!condition)
            {
                failures.Add(failure);
            }
        }
    }

    private static bool IsAbsoluteHttp(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private static bool IsHttps(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
