using Microsoft.EntityFrameworkCore;

namespace SlowOrders.Api;

public class Customer { public int Id { get; set; } public required string Name { get; set; } }

public class Product { public int Id { get; set; } public required string Name { get; set; } public decimal Price { get; set; } }

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public required string Status { get; set; }
    public List<OrderLine> Lines { get; } = [];
}

public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Order>().Property(o => o.Status).HasMaxLength(20).IsUnicode(false);
        b.Entity<Order>().Property(o => o.CreatedAt).HasPrecision(0);
        b.Entity<OrderLine>().Property(l => l.UnitPrice).HasPrecision(10, 2);
        b.Entity<Product>().Property(p => p.Price).HasPrecision(10, 2);
    }
}

public record OrderDto(int Id, DateTime CreatedAt, string Status, IReadOnlyList<LineDto> Lines)
{
    // Added up here, not in SQL: SUM() returns a wider decimal, so the JSON would change from 1122.00 to 1122.0000.
    public decimal Total => Lines.Sum(l => l.Quantity * l.UnitPrice);
}

public record LineDto(int Id, string Product, int Quantity, decimal UnitPrice);

public record SummaryDto(int CustomerId, string Name, int Orders, int Items, decimal Spent, DateTime? LastOrderAt);
