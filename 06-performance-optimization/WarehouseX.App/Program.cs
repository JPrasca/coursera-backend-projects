using System.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Data;
using WarehouseX.App.Models;
using WarehouseX.App.Services;

var interceptor = new QueryCountInterceptor();
await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();

var options = new DbContextOptionsBuilder<WarehouseDbContext>()
    .UseSqlite(connection)
    .AddInterceptors(interceptor)
    .Options;

await using var db = new WarehouseDbContext(options);
await DatabaseSeeder.SeedAsync(db, productCount: 500, orderCount: 10_000);

Console.WriteLine("=== WarehouseX Performance Optimization & Debugging Demo ===");
Console.WriteLine($"Productos cargados: {await db.Products.CountAsync()} | Pedidos cargados: {await db.Orders.CountAsync()}");
Console.WriteLine();

// 1. Actividad 2: Optimización de consulta SQL
var sqlService = new SqlTuningService(db);
await sqlService.DropNonPrimaryIndexesAsync();

var baselineSql = await sqlService.BenchmarkQueryAsync(SqlTuningService.OriginalQuerySql, "Electronics", iterations: 10);
await sqlService.CreateCoveringIndexesAsync();
var optimizedSql = await sqlService.BenchmarkQueryAsync(SqlTuningService.OptimizedQuerySql, "Electronics", iterations: 10);

Console.WriteLine("--- [Actividad 2] Consulta SQL Original vs Optimizada (10 ejecuciones promedio) ---");
Console.WriteLine($"Original   : {baselineSql.ElapsedMilliseconds:F3} ms | Filas: {baselineSql.Rows.Count}");
Console.WriteLine("  Plan     : " + string.Join(" -> ", baselineSql.ExecutionPlan));
Console.WriteLine($"Optimizada : {optimizedSql.ElapsedMilliseconds:F3} ms | Filas: {optimizedSql.Rows.Count}");
Console.WriteLine("  Plan     : " + string.Join(" -> ", optimizedSql.ExecutionPlan));
Console.WriteLine();

// 2. Actividad 3: Optimización de código de aplicación (N+1 y E/S)
var sampleOrders = await db.Orders.AsNoTracking().Take(500).ToListAsync();
var orderService = new OrderProcessingService(db);

// Calentamiento de compilación de consultas EF Core para medición justa
using (var warmupSink = new StringWriter())
{
    orderService.WriteOrderSummaryBaseline(sampleOrders.Take(1).ToList(), warmupSink);
    await orderService.WriteOrderSummaryOptimizedAsync(sampleOrders.Take(1).ToList(), warmupSink);
}

interceptor.Reset();
var swBaseline = Stopwatch.StartNew();
using (var sink = new StringWriter())
{
    orderService.WriteOrderSummaryBaseline(sampleOrders, sink);
}
swBaseline.Stop();
int baselineQueries = interceptor.ExecutedCommands;

interceptor.Reset();
var swOptimized = Stopwatch.StartNew();
using (var sink = new StringWriter())
{
    await orderService.WriteOrderSummaryOptimizedAsync(sampleOrders, sink);
}
swOptimized.Stop();
int optimizedQueries = interceptor.ExecutedCommands;

Console.WriteLine("--- [Actividad 3] Procesamiento de 500 pedidos (Baseline N+1 vs Optimizado) ---");
Console.WriteLine($"Baseline   : {swBaseline.Elapsed.TotalMilliseconds:F3} ms | Consultas SQL: {baselineQueries}");
Console.WriteLine($"Optimizado : {swOptimized.Elapsed.TotalMilliseconds:F3} ms | Consultas SQL: {optimizedQueries}");
Console.WriteLine();

// 3. Actividad 4: Depuración y manejo seguro de casos extremos
Console.WriteLine("--- [Actividad 4] Validación de casos extremos en TryProcessOrder ---");
var edgeCases = new (string Label, Order? Order)[]
{
    ("Pedido nulo", null),
    ("Cantidad <= 0", new Order { ProductId = 1, Quantity = 0 }),
    ("Producto inexistente", new Order { ProductId = 999_999, Quantity = 2 }),
    ("Stock insuficiente", new Order { ProductId = 1, Quantity = 999_999 }),
    ("Pedido válido", new Order { ProductId = 1, Quantity = 3 })
};

using var silentOut = new StringWriter();
foreach (var (label, candidate) in edgeCases)
{
    var result = orderService.TryProcessOrder(candidate, silentOut);
    Console.WriteLine($"[{label}] Success={result.Success} | {result.Message}");
}
