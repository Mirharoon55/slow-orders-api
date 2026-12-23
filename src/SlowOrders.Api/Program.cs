using Microsoft.EntityFrameworkCore;
using SlowOrders.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<QueryCounter>();
builder.Services.AddScoped<OrderQueries>();
builder.Services.AddDbContext<ShopDb>((sp, options) => options
    .UseSqlServer(builder.Configuration.GetConnectionString("Shop"))
    .AddInterceptors(sp.GetRequiredService<QueryCounter>()));

var app = builder.Build();

app.MapGet("/slow/customers/{id:int}/orders", (int id, OrderQueries q, QueryCounter c, HttpResponse r, CancellationToken ct, int take = 20) =>
    Answer(q.SlowAsync, id, take, c, r, ct));

app.MapGet("/fast/customers/{id:int}/orders", (int id, OrderQueries q, QueryCounter c, HttpResponse r, CancellationToken ct, int take = 20) =>
    Answer(q.FastAsync, id, take, c, r, ct));

app.MapGet("/slow/customers/{id:int}/summary", async (int id, OrderQueries q, QueryCounter c, HttpResponse r, CancellationToken ct) =>
{
    var summary = await q.SlowSummaryAsync(id, ct);
    r.Headers["X-Sql-Queries"] = c.Count.ToString();
    return summary is null ? Results.NotFound() : Results.Ok(summary);
});

app.Run();

static async Task<IResult> Answer(
    Func<int, int, CancellationToken, Task<List<OrderDto>>> query,
    int customerId, int take, QueryCounter counter, HttpResponse response, CancellationToken ct)
{
    if (take is < 1 or > OrderQueries.MaxTake)
        return Results.BadRequest($"take must be between 1 and {OrderQueries.MaxTake}.");

    var orders = await query(customerId, take, ct);
    response.Headers["X-Sql-Queries"] = counter.Count.ToString();
    return Results.Ok(orders);
}

public partial class Program;
