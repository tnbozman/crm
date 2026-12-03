using Crm.Access.Persistence;
using Crm.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Crm.Access.Tests;

/// <summary>A fresh database with the Access migrations applied, one per test class (real SQL Server, never mocked).</summary>
public sealed class AccessDatabase : IAsyncLifetime
{
    private readonly SqlFixture sql = new();

    public string ConnectionString => sql.ConnectionString;

    internal AccessDbContext CreateDbContext() =>
        new(AccessPersistence.Configure(new DbContextOptionsBuilder<AccessDbContext>(), ConnectionString).Options);

    public async ValueTask InitializeAsync()
    {
        await sql.InitializeAsync();
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public ValueTask DisposeAsync() => sql.DisposeAsync();

    /// <summary>Deletes every row, keeping the schema. Call at the start of a test that needs empty tables.</summary>
    public Task ResetAsync() => sql.ResetAsync();
}
