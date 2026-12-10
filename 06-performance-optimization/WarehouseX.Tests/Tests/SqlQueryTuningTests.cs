using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Data;
using WarehouseX.App.Services;

namespace WarehouseX.Tests.Tests;

[TestFixture]
public class SqlQueryTuningTests
{
    private SqliteConnection _connection = null!;
    private WarehouseDbContext _db = null!;
    private SqlTuningService _sqlService = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<WarehouseDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new WarehouseDbContext(options);
        await DatabaseSeeder.SeedAsync(_db, productCount: 200, orderCount: 2_000);
        _sqlService = new SqlTuningService(_db);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task OptimizedQuery_ReturnsSameResults_AndEliminatesTableScans()
    {
        await _sqlService.DropNonPrimaryIndexesAsync();
        var baseline = await _sqlService.BenchmarkQueryAsync(SqlTuningService.OriginalQuerySql, "Electronics", iterations: 1);

        await _sqlService.CreateCoveringIndexesAsync();
        var optimized = await _sqlService.BenchmarkQueryAsync(SqlTuningService.OptimizedQuerySql, "Electronics", iterations: 1);

        Assert.That(optimized.Rows, Is.EquivalentTo(baseline.Rows));
        Assert.That(optimized.Rows, Is.Ordered.Descending.By(nameof(ProductSalesSummary.TotalSold)));
        Assert.That(optimized.Rows, Is.Not.Empty);

        Assert.That(baseline.ExecutionPlan.Any(step => step.Contains("SCAN", StringComparison.OrdinalIgnoreCase)), Is.True);
        Assert.That(optimized.ExecutionPlan.Any(step => step.Contains("SCAN", StringComparison.OrdinalIgnoreCase)), Is.False);
        Assert.That(optimized.ExecutionPlan.Any(step => step.Contains("COVERING INDEX", StringComparison.OrdinalIgnoreCase)), Is.True);
        Assert.That(optimized.ExecutionPlan.Any(step => step.Contains("TEMP B-TREE FOR GROUP BY", StringComparison.OrdinalIgnoreCase)), Is.False);
    }
}
