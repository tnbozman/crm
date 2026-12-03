namespace Crm.SharedKernel.Locking;

/// <summary>
/// A named lock shared by every host instance (ADR-016): for work only one instance may do at a time, such as a module's
/// outbox relay. The host registers the database's implementation (PostgreSQL advisory locks, ADR-020).
/// </summary>
public interface IDistributedLock
{
    /// <summary>
    /// Takes the lock on <paramref name="resource"/> without waiting. Returns a handle that releases it when disposed, or
    /// null when another holder has it.
    /// </summary>
    Task<IAsyncDisposable?> TryAcquireAsync(string resource, CancellationToken cancellationToken);
}
