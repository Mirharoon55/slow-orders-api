using Microsoft.EntityFrameworkCore;

namespace SlowOrders.Api;

/// <summary>The same question answered twice: "the newest orders of one customer, with their lines".</summary>
public class OrderQueries(ShopDb db)
{
    public const int MaxTake = 100;

    /// <summary>
    /// BEFORE. One query for the orders, then one per order for its lines, then one per new product (N+1).
    /// Every line looks harmless in review, which is why this reaches production.
    /// </summary>
    public async Task<List<OrderDto>> SlowAsync(int customerId, int take, CancellationToken ct)
    {
        var orders = await db.Orders
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .Take(take)
            .ToListAsync(ct);

        var result = new List<OrderDto>();
        foreach (var order in orders)
        {
            var lines = await db.OrderLines
                .Where(l => l.OrderId == order.Id)
                .OrderBy(l => l.Id)
                .ToListAsync(ct);

            var lineDtos = new List<LineDto>();
            foreach (var line in lines)
            {
                var product = await db.Products.FindAsync([line.ProductId], ct);
                lineDtos.Add(new LineDto(line.Id, product!.Name, line.Quantity, line.UnitPrice));
            }

            result.Add(new OrderDto(order.Id, order.CreatedAt, order.Status, lineDtos));
        }
        return result;
    }

    /// <summary>AFTER. One round trip, only the columns the response needs, no change tracking.</summary>
    public Task<List<OrderDto>> FastAsync(int customerId, int take, CancellationToken ct) =>
        db.Orders
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .Take(take)
            .Select(o => new OrderDto(
                o.Id, o.CreatedAt, o.Status,
                o.Lines.OrderBy(l => l.Id)
                    .Select(l => new LineDto(l.Id, l.Product.Name, l.Quantity, l.UnitPrice))
                    .ToList()))
            .AsNoTracking()
            .ToListAsync(ct);

    /// <summary>STUDENT TASK (lecture 12). Same disease as SlowAsync: one query per order. Fix it with one query.</summary>
    public async Task<SummaryDto?> SlowSummaryAsync(int customerId, CancellationToken ct)
    {
        var customer = await db.Customers.FindAsync([customerId], ct);
        if (customer is null) return null;

        var orders = await db.Orders.Where(o => o.CustomerId == customerId).ToListAsync(ct);
        int items = 0;
        decimal spent = 0;
        foreach (var order in orders)
        {
            var lines = await db.OrderLines.Where(l => l.OrderId == order.Id).ToListAsync(ct);
            items += lines.Sum(l => l.Quantity);
            spent += lines.Sum(l => l.Quantity * l.UnitPrice);
        }
        DateTime? last = orders.Count == 0 ? null : orders.Max(o => o.CreatedAt);
        return new SummaryDto(customer.Id, customer.Name, orders.Count, items, spent, last);
    }
}
