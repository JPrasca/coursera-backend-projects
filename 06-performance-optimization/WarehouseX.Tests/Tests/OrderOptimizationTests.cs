using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Data;
using WarehouseX.App.Models;
using WarehouseX.App.Services;

namespace WarehouseX.Tests.Tests;

[TestFixture]
public class OrderOptimizationTests
{
    private SqliteConnection _connection = null!;
    private QueryCountInterceptor _interceptor = null!;
    private WarehouseDbContext _db = null!;
    private OrderProcessingService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _interceptor = new QueryCountInterceptor();
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<WarehouseDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_interceptor)
            .Options;

        _db = new WarehouseDbContext(options);
        await DatabaseSeeder.SeedAsync(_db, productCount: 50, orderCount: 150);
        _service = new OrderProcessingService(_db);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task OptimizedOrderSummary_ProducesIdenticalOutput_WithSingleDatabaseQuery()
    {
        var orders = await _db.Orders.AsNoTracking().Take(100).ToListAsync();

        _interceptor.Reset();
        using var baselineWriter = new StringWriter();
        _service.WriteOrderSummaryBaseline(orders, baselineWriter);
        int baselineQueries = _interceptor.ExecutedCommands;

        _interceptor.Reset();
        using var optimizedWriter = new StringWriter();
        await _service.WriteOrderSummaryOptimizedAsync(orders, optimizedWriter);
        int optimizedQueries = _interceptor.ExecutedCommands;

        Assert.That(optimizedWriter.ToString(), Is.EqualTo(baselineWriter.ToString()));
        Assert.That(baselineQueries, Is.EqualTo(100));
        Assert.That(optimizedQueries, Is.EqualTo(1));
    }

    [Test]
    public async Task OptimizedOrderSummary_EmptyOrders_ExecutesZeroQueries()
    {
        _interceptor.Reset();
        using var writer = new StringWriter();
        await _service.WriteOrderSummaryOptimizedAsync([], writer);

        Assert.That(_interceptor.ExecutedCommands, Is.EqualTo(0));
        Assert.That(writer.ToString(), Is.Empty);
    }

    [Test]
    public async Task OptimizedOrderSummary_MissingProduct_DoesNotThrowNullReference()
    {
        var orphanOrders = new List<Order>
        {
            new() { Id = 9001, ProductId = 999_999, Quantity = 4 }
        };

        using var writer = new StringWriter();
        await _service.WriteOrderSummaryOptimizedAsync(orphanOrders, writer);

        Assert.That(writer.ToString(), Does.Contain("Order 9001: Unknown Product - 4"));
    }
}
