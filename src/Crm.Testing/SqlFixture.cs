using Npgsql;
using Respawn;
using Respawn.Graph;
using Xunit;

namespace Crm.Testing;

/// <summary>
/// A uniquely named database on the test PostgreSQL server, created on initialise and dropped on dispose.
/// Use one per test class (<c>IClassFixture&lt;SqlFixture&gt;</c>) so classes can run in parallel.
/// The server comes from <c>CRM_DB_HOST</c> (optionally <c>host:port</c>), credentials from <c>CRM_DB_USER</c>
/// (default <c>postgres</c>) and <c>CRM_DB_PASSWORD</c>: set by the devcontainer and CI, never written in code.
/// </summary>
public sealed class SqlFixture : IAsyncLifetime
{
    /// <summary>The maintenance database every PostgreSQL server has; databases are created and dropped from it.</summary>
    public const string MaintenanceDatabase = "postgres";

    public string DatabaseName { get; } = $"crm_test_{Guid.NewGuid():N}";

    public string ConnectionString => Build(DatabaseName);

    public static string MaintenanceConnectionString() => Build(MaintenanceDatabase);

    public async ValueTask InitializeAsync() =>
        await ExecuteOnMaintenanceAsync($"CREATE DATABASE \"{DatabaseName}\";").ConfigureAwait(false);

    public async ValueTask DisposeAsync()
    {
        await using (var connection = new NpgsqlConnection(ConnectionString))
        {
            NpgsqlConnection.ClearPool(connection);
        }

        // FORCE ends any connection still open on the database (PostgreSQL 13 and later).
        await ExecuteOnMaintenanceAsync($"DROP DATABASE IF EXISTS \"{DatabaseName}\" WITH (FORCE);").ConfigureAwait(false);
    }

    /// <summary>
    /// Deletes every row in the fixture database (Respawn), keeping the schema and the migrations history.
    /// Call it at the start of each test that needs empty tables.
    /// </summary>
    public async Task ResetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync().ConfigureAwait(false);

        // Created per reset so tables added after the fixture started (migrations, test tables) are included.
        // Every module keeps its migrations history in its own schema, so the history table is ignored by name.
        var respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = [new Table("__EFMigrationsHistory")],
        }).ConfigureAwait(false);
        await respawner.ResetAsync(connection).ConfigureAwait(false);
    }

    private static async Task ExecuteOnMaintenanceAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(MaintenanceConnectionString());
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private static string Build(string database)
    {
        var (host, port) = HostAndPort(Required("CRM_DB_HOST"));
        return new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = database,
            Username = Environment.GetEnvironmentVariable("CRM_DB_USER") is { Length: > 0 } user ? user : "postgres",
            Password = Required("CRM_DB_PASSWORD"),
        }.ConnectionString;
    }

    private static (string Host, int Port) HostAndPort(string value) =>
        value.Split(':') is [var host, var port] ? (host, int.Parse(port, System.Globalization.CultureInfo.InvariantCulture)) : (value, 5432);

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{name} is not set. The devcontainer and CI set it; see docs/testing.md.");
}
