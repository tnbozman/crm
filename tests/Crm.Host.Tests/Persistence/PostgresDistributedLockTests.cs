using Crm.Host.Persistence;
using Crm.Testing;
using Shouldly;
using Xunit;

namespace Crm.Host.Tests.Persistence;

/// <summary>S1-11: the PostgreSQL advisory lock behind IDistributedLock (ADR-016, ADR-020).</summary>
[Trait("Category", TestCategories.Integration)]
public sealed class PostgresDistributedLockTests : IAsyncLifetime
{
    private readonly SqlFixture sql = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => sql.InitializeAsync();

    public ValueTask DisposeAsync() => sql.DisposeAsync();

    private PostgresDistributedLock NewLock() => new(sql.ConnectionString);

    [Fact]
    public async Task TryAcquire_WhenFree_ReturnsAHandle()
    {
        await using var handle = await NewLock().TryAcquireAsync("crm:test:free", Cancellation);

        handle.ShouldNotBeNull();
    }

    [Fact]
    public async Task TryAcquire_WhileAnotherInstanceHoldsIt_ReturnsNull_WithoutWaiting()
    {
        await using var held = await NewLock().TryAcquireAsync("crm:test:held", Cancellation);

        var second = await NewLock().TryAcquireAsync("crm:test:held", Cancellation);

        held.ShouldNotBeNull();
        second.ShouldBeNull("another host instance holds it");
    }

    [Fact]
    public async Task TryAcquire_AfterTheHolderReleases_Succeeds()
    {
        var held = (await NewLock().TryAcquireAsync("crm:test:released", Cancellation)).ShouldNotBeNull();
        await held.DisposeAsync();

        await using var again = await NewLock().TryAcquireAsync("crm:test:released", Cancellation);

        again.ShouldNotBeNull();
    }

    [Fact]
    public async Task TryAcquire_DifferentResources_DoNotBlockEachOther()
    {
        await using var a = await NewLock().TryAcquireAsync("crm:test:a", Cancellation);
        await using var b = await NewLock().TryAcquireAsync("crm:test:b", Cancellation);

        a.ShouldNotBeNull();
        b.ShouldNotBeNull();
    }
}
