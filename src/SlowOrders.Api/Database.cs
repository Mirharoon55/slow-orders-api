using Microsoft.Data.SqlClient;

namespace SlowOrders.Api;

/// <summary>Creates and fills the demo database from the plain SQL scripts in Db/.</summary>
public static class Database
{
    public static async Task CreateAsync(string connectionString, int customers, int orders, string? dataDir = null)
    {
        var target = new SqlConnectionStringBuilder(connectionString);
        var name = target.InitialCatalog;
        if (string.IsNullOrEmpty(name) || name.Any(c => !char.IsLetterOrDigit(c) && c != '_'))
            throw new ArgumentException($"Unexpected database name '{name}'.");

        await DropAsync(connectionString);
        var files = dataDir is null ? "" :
            $" ON (NAME = {name}, FILENAME = '{Path.Combine(dataDir, name + ".mdf").Replace("'", "''")}')" +
            $" LOG ON (NAME = {name}_log, FILENAME = '{Path.Combine(dataDir, name + ".ldf").Replace("'", "''")}')";
        await ExecuteAsync(Master(target), $"CREATE DATABASE [{name}]{files}; ALTER DATABASE [{name}] SET RECOVERY SIMPLE;");

        await RunScriptAsync(connectionString, "001_schema.sql");
        await RunScriptAsync(connectionString, "seed.sql",
            new SqlParameter("@Customers", customers), new SqlParameter("@Orders", orders));
    }

    public static async Task DropAsync(string connectionString)
    {
        var target = new SqlConnectionStringBuilder(connectionString);
        SqlConnection.ClearAllPools();
        await ExecuteAsync(Master(target),
            $"IF DB_ID(N'{target.InitialCatalog}') IS NOT NULL BEGIN " +
            $"ALTER DATABASE [{target.InitialCatalog}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{target.InitialCatalog}]; END");
    }

    public static async Task RunScriptAsync(string connectionString, string script, params SqlParameter[] parameters)
    {
        await using var stream = typeof(Database).Assembly.GetManifestResourceStream(script)
            ?? throw new FileNotFoundException(script);
        using var reader = new StreamReader(stream);
        await ExecuteAsync(connectionString, await reader.ReadToEndAsync(), parameters);
    }

    private static string Master(SqlConnectionStringBuilder target) =>
        new SqlConnectionStringBuilder(target.ConnectionString) { InitialCatalog = "master" }.ConnectionString;

    private static async Task ExecuteAsync(string connectionString, string sql, params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 600 };
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }
}
