using System.Data;
using Dapper;
using DotNet.Testcontainers.Builders;
using Npgsql;
using Testcontainers.PostgreSql;

namespace RPSSL.Application.Tests.Repositories;

[TestClass]
public abstract class RepositoryIntegrationTestBase
{
    private static PostgreSqlContainer _container = null!;
    protected static IDbConnection DbConnection = null!;

    [AssemblyInitialize]
    public static async Task AssemblyInitialize(TestContext _)
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(5432))
            .Build();

        await _container.StartAsync();

        DbConnection = new NpgsqlConnection(_container.GetConnectionString());
        DbConnection.Open();

        await ApplySchemaAsync();
    }

    [AssemblyCleanup]
    public static async Task AssemblyCleanup()
    {
        DbConnection.Close();
        await _container.StopAsync();
        await _container.DisposeAsync();
    }

    private static async Task ApplySchemaAsync()
    {
        var sqlPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "scripts", "sql_scripts", "DB_INIT_PG.sql");

        var fullPath = Path.GetFullPath(sqlPath);
        var sql = await File.ReadAllTextAsync(fullPath);

        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    protected static async Task CleanTablesAsync(params string[] tables)
    {
        foreach (var table in tables.Reverse())
        {
            await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
            cmd.CommandText = $"TRUNCATE {table} RESTART IDENTITY CASCADE;";
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
