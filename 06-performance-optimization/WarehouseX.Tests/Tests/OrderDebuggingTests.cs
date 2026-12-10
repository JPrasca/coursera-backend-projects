using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Data;
using WarehouseX.App.Models;
using WarehouseX.App.Services;

namespace WarehouseX.Tests.Tests;

[TestFixture]
public class OrderDebuggingTests
{
    private SqliteConnection _connection = null!;
    private WarehouseDbContext _db = null!;
    private OrderProcessingService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<WarehouseDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new WarehouseDbContext(options);
        await _db.Database.EnsureCreatedAsync();

        _db.Products.Add(new Product
        {
            Id = 1,
            Name = "Sensor RFID",
            Category = "Electronics",
            Stock = 10
        });
        await _db.SaveChangesAsync();

        _service = new OrderProcessingService(_db);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public void ProcessOrder_NullOrder_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _service.ProcessOrder(null!));
    }

    [TestCase(0)]
    [TestCase(-5)]
    public void ProcessOrder_NonPositiveQuantity_ThrowsArgumentOutOfRangeException(int invalidQty)
    {
        var order = new Order { ProductId = 1, Quantity = invalidQty };
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.ProcessOrder(order));
    }

    [Test]
    public void ProcessOrder_MissingProduct_ThrowsKeyNotFoundException()
    {
        var order = new Order { ProductId = 999, Quantity = 2 };
        Assert.Throws<KeyNotFoundException>(() => _service.ProcessOrder(order));
    }

    [Test]
    public void ProcessOrder_InsufficientStock_ThrowsInvalidOperationException_AndPreservesStock()
    {
        var order = new Order { ProductId = 1, Quantity = 25 };

        Assert.Throws<InvalidOperationException>(() => _service.ProcessOrder(order));

        var product = _db.Products.AsNoTracking().Single(p => p.Id == 1);
        Assert.That(product.Stock, Is.EqualTo(10));
    }

    [Test]
    public void ProcessOrder_ValidOrder_UpdatesStockAndPersistsOrder()
    {
        var order = new Order { ProductId = 1, Quantity = 4 };
        using var output = new StringWriter();

        _service.ProcessOrder(order, output);

        var product = _db.Products.AsNoTracking().Single(p => p.Id == 1);
        Assert.That(product.Stock, Is.EqualTo(6));
        Assert.That(_db.Orders.Count(), Is.EqualTo(1));
        Assert.That(output.ToString(), Does.Contain($"Order {order.Id} processed."));
    }

    [Test]
    public void TryProcessOrder_HandlesAllEdgeCasesWithoutCrashing()
    {
        var nullResult = _service.TryProcessOrder(null);
        var zeroQtyResult = _service.TryProcessOrder(new Order { ProductId = 1, Quantity = 0 });
        var missingResult = _service.TryProcessOrder(new Order { ProductId = 404, Quantity = 1 });
        var stockResult = _service.TryProcessOrder(new Order { ProductId = 1, Quantity = 50 });
        var validResult = _service.TryProcessOrder(new Order { ProductId = 1, Quantity = 3 }, TextWriter.Null);

        Assert.Multiple(() =>
        {
            Assert.That(nullResult.Success, Is.False);
            Assert.That(zeroQtyResult.Success, Is.False);
            Assert.That(missingResult.Success, Is.False);
            Assert.That(stockResult.Success, Is.False);
            Assert.That(validResult.Success, Is.True);
            Assert.That(_db.Products.AsNoTracking().Single(p => p.Id == 1).Stock, Is.EqualTo(7));
        });
    }
}
