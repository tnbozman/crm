using Crm.SharedKernel.Modules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Access.Persistence;

internal static class AccessPersistence
{
    /// <summary>Registers the DbContext. The connection string is read when a context is first created, not at startup.</summary>
    public static IServiceCollection AddAccessDbContext(this IServiceCollection services, IConfiguration configuration) =>
        services.AddDbContext<AccessDbContext>(options => Configure(
            options,
            configuration.GetConnectionString(ModuleDatabase.ConnectionStringName)
                ?? throw new InvalidOperationException($"ConnectionStrings:{ModuleDatabase.ConnectionStringName} is not configured.")));

    /// <summary>PostgreSQL (Npgsql), with the migrations history table in the module's schema.</summary>
    public static TBuilder Configure<TBuilder>(TBuilder options, string connectionString)
        where TBuilder : DbContextOptionsBuilder
    {
        options.UseNpgsql(connectionString, sql => sql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, AccessDbContext.Schema));
        return options;
    }
}
