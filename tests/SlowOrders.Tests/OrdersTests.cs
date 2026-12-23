using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SlowOrders.Api;
using Xunit;

namespace SlowOrders.Tests;

/// <summary>A real SQL Server database with a small data set: 10 customers, 25 orders each, 3 lines per order.</summary>
public class ShopFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string Connection =
        Environment.GetEnvironmentVariable("TEST_SQL") is { Length: > 0 } custom ? custom :
        @"Server=(localdb)\MSSQLLocalDB;Database=SlowOrdersTests;Integrated Security=true;TrustServerCertificate=true";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Shop", Connection);

    public async Task InitializeAsync()
    {
        await Database.CreateAsync(Connection, customers: 10, orders: 250);
        await Database.RunScriptAsync(Connection, "002_indexes_up.sql");
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DropAsync(Connection);
    }
}

public class OrdersTests(ShopFixture shop) : IClassFixture<ShopFixture>
{
    private readonly HttpClient _client = shop.CreateClient();

    [Theory]
    [InlineData(1, 20)]
    [InlineData(10, 100)]
    [InlineData(5, 1)]
    public async Task Fast_returns_exactly_the_same_json_as_slow(int customer, int take)
    {
        var slow = await _client.GetStringAsync($"/slow/customers/{customer}/orders?take={take}");
        var fast = await _client.GetStringAsync($"/fast/customers/{customer}/orders?take={take}");

        Assert.Equal(slow, fast);
    }

    [Fact]
    public async Task Fast_uses_one_query_however_many_orders_there_are()
    {
        Assert.Equal(1, await CountQueries("/fast/customers/1/orders?take=1"));
        Assert.Equal(1, await CountQueries("/fast/customers/1/orders?take=20"));
    }

    [Fact]
    public async Task Slow_needs_more_queries_for_more_orders()
    {
        // 1 for the orders + 20 for their lines + at least 1 for products
        Assert.True(await CountQueries("/slow/customers/1/orders?take=20") > 21);
    }

    [Fact]
    public async Task Orders_are_newest_first_with_correct_totals()
    {
        using var json = JsonDocument.Parse(await _client.GetStringAsync("/fast/customers/3/orders?take=20"));
        var orders = json.RootElement.EnumerateArray().ToList();

        Assert.Equal(20, orders.Count);
        var dates = orders.Select(o => o.GetProperty("createdAt").GetDateTime()).ToList();
        Assert.Equal(dates.OrderDescending(), dates);
        Assert.All(orders, o =>
        {
            var lines = o.GetProperty("lines").EnumerateArray().ToList();
            Assert.Equal(3, lines.Count);
            Assert.Equal(
                lines.Sum(l => l.GetProperty("quantity").GetInt32() * l.GetProperty("unitPrice").GetDecimal()),
                o.GetProperty("total").GetDecimal());
        });
    }

    [Fact]
    public async Task Unknown_customer_gets_an_empty_list() =>
        Assert.Equal("[]", await _client.GetStringAsync("/fast/customers/999/orders"));

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Take_is_limited(int take) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync($"/fast/customers/1/orders?take={take}")).StatusCode);

    [Fact]
    public async Task Slow_summary_works_but_needs_a_query_per_order()
    {
        using var json = JsonDocument.Parse(await _client.GetStringAsync("/slow/customers/3/summary"));
        Assert.True(json.RootElement.GetProperty("orders").GetInt32() >= 20);
        Assert.True(json.RootElement.GetProperty("spent").GetDecimal() > 0);
        Assert.True(await CountQueries("/slow/customers/3/summary") > 21);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/slow/customers/999/summary")).StatusCode);
    }

    private async Task<int> CountQueries(string url)
    {
        using var response = await _client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return int.Parse(response.Headers.GetValues("X-Sql-Queries").Single());
    }
}
