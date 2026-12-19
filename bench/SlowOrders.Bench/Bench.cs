// Measures the 4 combinations of (code before/after) x (indexes off/on), so each fix gets its own number.
// Usage: dotnet run -c Release --project bench/SlowOrders.Bench [folder for the database files]
using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using SlowOrders.Api;

const int Customers = 20_000, Orders = 500_000, Warmup = 5, Requests = 100, Take = 20;
const string Connection =
    @"Server=(localdb)\MSSQLLocalDB;Database=SlowOrdersDemo;Integrated Security=true;TrustServerCertificate=true";

if (args.Length > 0) Directory.CreateDirectory(args[0]);
Console.WriteLine($"Seeding {Customers:N0} customers, {Orders:N0} orders, {Orders * 3:N0} lines ...");
await Database.CreateAsync(Connection, Customers, Orders, args.Length > 0 ? Path.GetFullPath(args[0]) : null);

await using var app = new Shop(Connection);
using var client = app.CreateClient();

Console.WriteLine("| Code | Indexes | SQL queries per request | Logical reads per request | Median | p95 |");
Console.WriteLine("|---|---|---:|---:|---:|---:|");
foreach (var indexes in new[] { false, true })
{
    await Database.RunScriptAsync(Connection, indexes ? "002_indexes_up.sql" : "002_indexes_down.sql");
    foreach (var code in new[] { "slow", "fast" })
        await MeasureAsync(code, indexes);
}

async Task MeasureAsync(string code, bool indexes)
{
    var random = new Random(42); // the same customers for every combination
    var ids = Enumerable.Range(0, Warmup + Requests).Select(_ => random.Next(1, Customers + 1)).ToArray();

    foreach (var id in ids.Take(Warmup)) await GetAsync(code, id);

    var readsBefore = await LogicalReadsAsync();
    var times = new List<double>();
    var queries = 0;
    foreach (var id in ids.Skip(Warmup))
    {
        var start = Stopwatch.GetTimestamp();
        queries += await GetAsync(code, id);
        times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
    var reads = await LogicalReadsAsync() - readsBefore;

    times.Sort();
    Console.WriteLine($"| {(code == "slow" ? "before" : "after")} | {(indexes ? "yes" : "no")} | " +
        $"{(double)queries / Requests:N1} | {reads / Requests:N0} | " +
        $"{(times[Requests / 2 - 1] + times[Requests / 2]) / 2:N1} ms | {times[(int)(Requests * 0.95) - 1]:N1} ms |");
}

async Task<int> GetAsync(string code, int customer)
{
    using var response = await client.GetAsync($"/{code}/customers/{customer}/orders?take={Take}");
    response.EnsureSuccessStatusCode();
    await response.Content.ReadAsByteArrayAsync();
    return int.Parse(response.Headers.GetValues("X-Sql-Queries").Single());
}

// Session counters are reset when a pooled connection is reused, so read the plan cache totals for this database.
async Task<long> LogicalReadsAsync()
{
    await using var connection = new SqlConnection(Connection);
    await connection.OpenAsync();
    await using var command = new SqlCommand("""
        SELECT ISNULL(SUM(s.total_logical_reads), 0)
        FROM sys.dm_exec_query_stats s
        CROSS APPLY sys.dm_exec_plan_attributes(s.plan_handle) a
        CROSS APPLY sys.dm_exec_sql_text(s.sql_handle) t
        WHERE a.attribute = 'dbid' AND CONVERT(int, a.value) = DB_ID() AND t.text NOT LIKE '%dm_exec%'
        """, connection);
    return (long)(await command.ExecuteScalarAsync())!;
}

// OrderQueries only marks which assembly to host; "Program" would mean this benchmark itself.
class Shop(string connection) : WebApplicationFactory<OrderQueries>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseContentRoot(AppContext.BaseDirectory);
        builder.UseSetting("ConnectionStrings:Shop", connection);
    }
}
