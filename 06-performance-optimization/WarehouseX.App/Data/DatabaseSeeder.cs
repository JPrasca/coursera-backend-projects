using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Models;

namespace WarehouseX.App.Data;

/// <summary>
/// Inicializa datos sintéticos reproducibles para pruebas y comparativas de rendimiento.
/// </summary>
public static class DatabaseSeeder
{
    private static readonly string[] Categories =
    [
        "Electronics",
        "Logistics",
        "Storage",
        "Packaging",
        "Safety"
    ];

    public static async Task SeedAsync(
        WarehouseDbContext db,
        int productCount = 500,
        int orderCount = 10_000,
        CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(42);
        var products = new List<Product>(productCount);

        for (int i = 1; i <= productCount; i++)
        {
            var category = Categories[(i - 1) % Categories.Length];
            products.Add(new Product
            {
                Name = $"{category} Item {i:D4}",
                Category = category,
                Stock = 500 + random.Next(0, 1500)
            });
        }

        await db.Products.AddRangeAsync(products, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var baseDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var orders = new List<Order>(orderCount);

        for (int i = 1; i <= orderCount; i++)
        {
            orders.Add(new Order
            {
                ProductId = products[random.Next(products.Count)].Id,
                Quantity = random.Next(1, 25),
                OrderDate = baseDate.AddMinutes(i * 5)
            });
        }

        await db.Orders.AddRangeAsync(orders, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
