using Crm.Access.Persistence;
using Crm.Testing;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Persistence;

public sealed class ModelTests
{
    [Fact]
    public void Model_HasNoPendingChanges_AgainstTheMigrations()
    {
        using var db = new AccessDbContext(
            AccessPersistence.Configure(new DbContextOptionsBuilder<AccessDbContext>(), "Host=model-only;Database=none").Options);

        db.Database.HasPendingModelChanges().ShouldBeFalse("run make migration-add module=Access name=<Change>");
    }
}

[Trait("Category", TestCategories.Integration)]
public sealed class MigrationsTests(AccessDatabase database) : IClassFixture<AccessDatabase>
{
    [Fact]
    public async Task Migrations_ApplyToEmptyDatabase_InTheModuleSchemaOnly()
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT DISTINCT table_schema FROM information_schema.tables WHERE table_type = 'BASE TABLE' AND table_schema NOT IN ('pg_catalog', 'information_schema')", connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var schemas = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            schemas.Add(reader.GetString(0));
        }

        schemas.ShouldBe([AccessDbContext.Schema], "every table, the migrations history included, is in the module's schema");
    }
}
