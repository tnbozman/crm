using Npgsql;
using Shouldly;
using Xunit;

namespace Crm.Testing.Tests;

[Trait("Category", TestCategories.Integration)]
public sealed class RespawnTests(SqlFixture sql) : IClassFixture<SqlFixture>
{
    [Fact]
    public async Task Respawn_ResetsData_BetweenTests()
    {
        await ExecuteAsync("""CREATE TABLE public."Sample" ("Id" int NOT NULL PRIMARY KEY); INSERT INTO public."Sample" VALUES (1), (2);""");

        await sql.ResetAsync();

        (await CountAsync()).ShouldBe(0);
    }

    private async Task<long> CountAsync()
    {
        await using var connection = new NpgsqlConnection(sql.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("""SELECT COUNT(*) FROM public."Sample" """, connection);
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task ExecuteAsync(string sqlText)
    {
        await using var connection = new NpgsqlConnection(sql.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sqlText, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
