using System.Data;
using System.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Data;

namespace WarehouseX.App.Services;

public sealed record ProductSalesSummary(string ProductName, long TotalSold);

public sealed record QueryBenchmarkResult(
    IReadOnlyList<ProductSalesSummary> Rows,
    IReadOnlyList<string> ExecutionPlan,
    double ElapsedMilliseconds);

/// <summary>
/// Servicio encargado de comparar la consulta SQL original frente a la consulta revisada e indexada.
/// </summary>
public class SqlTuningService
{
    public const string OriginalQuerySql = """
        SELECT p.ProductName, SUM(o.Quantity) AS TotalSold
        FROM Orders o
        JOIN Products p ON o.ProductID = p.ProductID
        WHERE p.Category = @category
        GROUP BY p.ProductName
        ORDER BY TotalSold DESC;
        """;

    public const string OptimizedQuerySql = """
        WITH FilteredProducts AS (
            SELECT ProductID, ProductName
            FROM Products
            WHERE Category = @category
        )
        SELECT
            fp.ProductName,
            SUM(o.Quantity) AS TotalSold
        FROM FilteredProducts fp
        INNER JOIN Orders o ON fp.ProductID = o.ProductID
        GROUP BY fp.ProductID, fp.ProductName
        ORDER BY TotalSold DESC, fp.ProductName ASC;
        """;

    private readonly WarehouseDbContext _db;

    public SqlTuningService(WarehouseDbContext db)
    {
        _db = db;
    }

    public async Task DropNonPrimaryIndexesAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.ExecuteSqlRawAsync(
            "DROP INDEX IF EXISTS IX_Orders_ProductID;", cancellationToken);
        await _db.Database.ExecuteSqlRawAsync(
            "DROP INDEX IF EXISTS IX_Products_Category_ProductID_ProductName;", cancellationToken);
        await _db.Database.ExecuteSqlRawAsync(
            "DROP INDEX IF EXISTS IX_Orders_ProductID_Quantity;", cancellationToken);
    }

    public async Task CreateCoveringIndexesAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS IX_Products_Category_ProductID_ProductName
                ON Products (Category, ProductID, ProductName);
            """, cancellationToken);

        await _db.Database.ExecuteSqlRawAsync("""
            CREATE INDEX IF NOT EXISTS IX_Orders_ProductID_Quantity
                ON Orders (ProductID, Quantity);
            """, cancellationToken);

        await _db.Database.ExecuteSqlRawAsync("ANALYZE;", cancellationToken);
    }

    public async Task<QueryBenchmarkResult> BenchmarkQueryAsync(
        string sql,
        string category = "Electronics",
        int iterations = 5,
        CancellationToken cancellationToken = default)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        var plan = await ExplainQueryPlanAsync(connection, sql, category, cancellationToken);
        List<ProductSalesSummary> rows = [];

        // Ejecución de calentamiento + mediciones repetidas para estabilizar el tiempo
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < iterations; i++)
        {
            rows = await ExecuteQueryAsync(connection, sql, category, cancellationToken);
        }
        sw.Stop();

        return new QueryBenchmarkResult(
            rows,
            plan,
            sw.Elapsed.TotalMilliseconds / Math.Max(1, iterations));
    }

    private static async Task<List<string>> ExplainQueryPlanAsync(
        System.Data.Common.DbConnection connection,
        string sql,
        string category,
        CancellationToken cancellationToken)
    {
        var plan = new List<string>();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"EXPLAIN QUERY PLAN {sql}";
        cmd.Parameters.Add(new SqliteParameter("@category", category));

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var detail = reader.GetString(3);
            plan.Add(detail);
        }

        return plan;
    }

    private static async Task<List<ProductSalesSummary>> ExecuteQueryAsync(
        System.Data.Common.DbConnection connection,
        string sql,
        string category,
        CancellationToken cancellationToken)
    {
        var rows = new List<ProductSalesSummary>();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add(new SqliteParameter("@category", category));

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new ProductSalesSummary(
                reader.GetString(0),
                reader.GetInt64(1)));
        }

        return rows;
    }
}
