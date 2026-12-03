using Crm.Access.Services;
using Crm.Host.Persistence;
using Crm.SharedKernel.Locking;
using Crm.Mediator;
using Crm.SharedKernel.Security;
using Crm.Testing.Outbox;
using Crm.SharedKernel.Modules;
using Crm.Testing.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;

namespace Crm.Access.Tests;

/// <summary>
/// The Access module's real container (AccessModule.AddServices, ValidateOnBuild and ValidateScopes) over a test database,
/// with keycloak-oidc configured as an identity provider, and every log entry captured.
/// </summary>
internal sealed class AccessServices : IAsyncDisposable
{
    private readonly ServiceProvider provider;
    private readonly AsyncServiceScope scope;
    private readonly CapturingLoggerProvider logs = new();

    private AccessServices(string connectionString, (string Name, string Issuer)[] extraProviders)
    {
        var services = Compose(connectionString, extraProviders, logs);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        scope = provider.CreateAsyncScope();
    }

    /// <summary>
    /// The Access module's services and what the host provides to every module: the environment (Keycloak is allowed only
    /// in Development), the message context, the current user (anonymous at sign-in) and the distributed lock.
    /// </summary>
    public static ServiceCollection Compose(string connectionString, (string Name, string Issuer)[] extraProviders, ILoggerProvider? logs = null)
    {
        var settings = new Dictionary<string, string?>
        {
            [$"ConnectionStrings:{ModuleDatabase.ConnectionStringName}"] = connectionString,
        };
        (string Name, string Issuer, string Mapper)[] providers =
            [("keycloak-oidc", "http://localhost:8080/realms/crm", "Keycloak"), .. extraProviders.Select(p => (p.Name, p.Issuer, "Keycloak"))];
        for (var i = 0; i < providers.Length; i++)
        {
            settings[$"Auth:IdentityProviders:{i}:Name"] = providers[i].Name;
            settings[$"Auth:IdentityProviders:{i}:Protocol"] = "Oidc";
            settings[$"Auth:IdentityProviders:{i}:Authority"] = providers[i].Issuer;
            settings[$"Auth:IdentityProviders:{i}:ClientId"] = "crm-web";
            settings[$"Auth:IdentityProviders:{i}:ClientSecret"] = "test-only-secret";
            settings[$"Auth:IdentityProviders:{i}:ClaimsMapper"] = providers[i].Mapper;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging(b =>
        {
            if (logs is not null)
            {
                b.AddProvider(logs);
            }

            b.SetMinimumLevel(LogLevel.Trace);
        });
        services.AddMetrics();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Development });
        services.AddSingleton<IMessageContext>(new TestMessageContext());
        services.AddSingleton<ICurrentUser>(CurrentUser.Anonymous);
        services.AddSingleton<IDistributedLock>(new PostgresDistributedLock(connectionString));
        new AccessModule().AddServices(services, configuration);
        return services;
    }

    public IReadOnlyCollection<CapturedLog> Logs => logs.Entries;

    public static AccessServices Create(AccessDatabase database, params (string Name, string Issuer)[] extraProviders) =>
        new(database.ConnectionString, extraProviders);

    /// <summary>One sign-in in its own scope, as each sign-in is its own request.</summary>
    public async Task<ExternalSignInResult> SignInAsync(ExternalIdentity identity, CancellationToken cancellationToken)
    {
        await using var request = provider.CreateAsyncScope();
        return await request.ServiceProvider.GetRequiredService<IExternalSignInService>().SignInAsync(identity, cancellationToken);
    }

    /// <summary>The test's own scope, as a request's services.</summary>
    public IServiceProvider Services => scope.ServiceProvider;

    public T Get<T>()
        where T : notnull => scope.ServiceProvider.GetRequiredService<T>();

    public async ValueTask DisposeAsync()
    {
        await scope.DisposeAsync();
        await provider.DisposeAsync();
    }
}
