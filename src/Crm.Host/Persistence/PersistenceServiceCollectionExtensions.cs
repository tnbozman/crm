using Crm.SharedKernel.Locking;
using Crm.SharedKernel.Modules;

namespace Crm.Host.Persistence;

/// <summary>The host's choice of database-specific implementations behind Crm.SharedKernel interfaces (ADR-016).</summary>
internal static class PersistenceServiceCollectionExtensions
{
    /// <summary>PostgreSQL advisory locks for IDistributedLock. The connection string is read on first use, not at startup.</summary>
    public static IServiceCollection AddCrmPersistence(this IServiceCollection services, IConfiguration configuration) =>
        services.AddSingleton<IDistributedLock>(_ => new PostgresDistributedLock(
            configuration.GetConnectionString(ModuleDatabase.ConnectionStringName)
                ?? throw new InvalidOperationException($"ConnectionStrings:{ModuleDatabase.ConnectionStringName} is not configured.")));
}
