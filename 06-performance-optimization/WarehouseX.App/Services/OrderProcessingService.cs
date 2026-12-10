using System.Text;
using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Data;
using WarehouseX.App.Models;

namespace WarehouseX.App.Services;

public sealed record OrderProcessResult(bool Success, string Message);

/// <summary>
/// Servicio de procesamiento de pedidos con implementaciones de referencia (baseline),
/// optimizada (Actividad 3) y depurada ante casos extremos (Actividad 4).
/// </summary>
public class OrderProcessingService
{
    private readonly WarehouseDbContext _db;

    public OrderProcessingService(WarehouseDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    /// <summary>
    /// Versión original ineficiente (Actividad 3): ejecuta N consultas individuales a BD (patrón N+1)
    /// y realiza una operación de E/S síncrona en cada iteración.
    /// </summary>
    public void WriteOrderSummaryBaseline(IReadOnlyList<Order> orders, TextWriter output)
    {
        foreach (var order in orders)
        {
            var product = _db.Products.FirstOrDefault(p => p.Id == order.ProductId);
            var productName = product?.Name ?? "Unknown Product";
            output.WriteLine($"Order {order.Id}: {productName} - {order.Quantity}");
        }
    }

    /// <summary>
    /// Versión optimizada (Actividad 3):
    /// 1. Elimina el problema N+1 mediante una sola consulta por lote con AsNoTracking y proyección.
    /// 2. Agrupa en memoria con Dictionary&lt;int, string&gt; para búsquedas O(1).
    /// 3. Minimiza la E/S usando StringBuilder y una única escritura asíncrona.
    /// </summary>
    public async Task WriteOrderSummaryOptimizedAsync(
        IReadOnlyList<Order> orders,
        TextWriter output,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(output);

        if (orders.Count == 0)
        {
            return;
        }

        var productIds = orders
            .Select(o => o.ProductId)
            .Distinct()
            .ToList();

        var productNames = await _db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Name })
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var buffer = new StringBuilder(capacity: orders.Count * 48);
        foreach (var order in orders)
        {
            var productName = productNames.TryGetValue(order.ProductId, out var name)
                ? name
                : "Unknown Product";
            buffer.AppendLine($"Order {order.Id}: {productName} - {order.Quantity}");
        }

        await output.WriteAsync(buffer.ToString());
    }

    /// <summary>
    /// Versión depurada y endurecida de ProcessOrder (Actividad 4):
    /// valida entradas nulas, cantidades inválidas, producto inexistente, stock insuficiente
    /// y persiste de forma atómica evitando referencias nulas y estados corruptos.
    /// </summary>
    public void ProcessOrder(Order order, TextWriter? output = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.ProductId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(order),
                order.ProductId,
                "ProductId must be greater than zero.");
        }

        if (order.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(order),
                order.Quantity,
                "Order quantity must be greater than zero.");
        }

        var product = _db.Products.Find(order.ProductId);
        if (product is null)
        {
            throw new KeyNotFoundException($"Product {order.ProductId} not found.");
        }

        if (product.Stock < order.Quantity)
        {
            throw new InvalidOperationException(
                $"Insufficient stock for product '{product.Name}' (available: {product.Stock}, requested: {order.Quantity}).");
        }

        using var transaction = _db.Database.BeginTransaction();
        product.Stock -= order.Quantity;

        if (order.Id == 0)
        {
            _db.Orders.Add(order);
        }

        _db.SaveChanges();
        transaction.Commit();

        (output ?? Console.Out).WriteLine($"Order {order.Id} processed.");
    }

    /// <summary>
    /// Envoltorio resiliente que captura excepciones esperadas e inesperadas para evitar
    /// caídas del sistema al procesar lotes de pedidos con registros defectuosos.
    /// </summary>
    public OrderProcessResult TryProcessOrder(Order? order, TextWriter? output = null)
    {
        try
        {
            ProcessOrder(order!, output);
            return new OrderProcessResult(true, $"Order {order!.Id} processed successfully.");
        }
        catch (ArgumentNullException ex)
        {
            return new OrderProcessResult(false, $"Invalid order payload: {ex.Message}");
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return new OrderProcessResult(false, $"Validation error: {ex.Message}");
        }
        catch (KeyNotFoundException ex)
        {
            return new OrderProcessResult(false, $"Missing resource: {ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            return new OrderProcessResult(false, $"Business rule violation: {ex.Message}");
        }
        catch (DbUpdateException ex)
        {
            return new OrderProcessResult(false, $"Database persistence error: {ex.Message}");
        }
    }
}
