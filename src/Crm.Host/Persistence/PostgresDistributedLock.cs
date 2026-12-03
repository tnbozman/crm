using Crm.SharedKernel.Locking;
using Npgsql;

namespace Crm.Host.Persistence;

/// <summary>
/// IDistributedLock over PostgreSQL session-level advisory locks (ADR-016, ADR-020). Each held lock keeps its own
/// connection open, because the lock belongs to that connection's session. The resource name is hashed to the lock key.
/// </summary>
internal sealed class PostgresDistributedLock(string connectionString) : IDistributedLock
{
    public async Task<IAsyncDisposable?> TryAcquireAsync(string resource, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);

        var connection = new NpgsqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            if (await ExecuteAsync(connection, "SELECT pg_try_advisory_lock(hashtextextended(@resource, 0));", resource, cancellationToken)
                    .ConfigureAwait(false))
            {
                return new Handle(connection, resource);
            }
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        await connection.DisposeAsync().ConfigureAwait(false);
        return null;
    }

    private static async Task<bool> ExecuteAsync(NpgsqlConnection connection, string sql, string resource, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("resource", resource);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is true;
    }

    private sealed class Handle(NpgsqlConnection connection, string resource) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await ExecuteAsync(connection, "SELECT pg_advisory_unlock(hashtextextended(@resource, 0));", resource, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            finally
            {
                // Closing ends the session, which releases the lock even if the unlock failed.
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}
