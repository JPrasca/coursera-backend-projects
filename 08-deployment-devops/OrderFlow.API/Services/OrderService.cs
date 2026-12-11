using Microsoft.EntityFrameworkCore;
using OrderFlow.API.Data;
using OrderFlow.API.DTOs;
using OrderFlow.API.Models;

namespace OrderFlow.API.Services;

public interface IOrderService
{
    Task<OrderResponse> CreateOrderAsync(int userId, CreateOrderRequest request, CancellationToken ct = default);
    Task<OrderResponse> CheckoutCartAsync(int userId, CheckoutCartRequest request, CancellationToken ct = default);
    Task<PagedResult<OrderResponse>> GetOrdersAsync(
        int currentUserId,
        bool isAdmin,
        OrderStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task<OrderResponse> GetOrderByIdAsync(int orderId, int currentUserId, bool isAdmin, CancellationToken ct = default);
    Task<OrderResponse> UpdateOrderStatusAsync(int orderId, OrderStatus newStatus, CancellationToken ct = default);
    Task<OrderResponse> CancelOrderAsync(int orderId, int currentUserId, bool isAdmin, CancellationToken ct = default);
}

public sealed class OrderService(
    OrderFlowDbContext db,
    IProductCacheService productCache,
    ILogger<OrderService> logger) : IOrderService
{
    public Task<OrderResponse> CreateOrderAsync(int userId, CreateOrderRequest request, CancellationToken ct = default)
    {
        return CreateOrderCoreAsync(
            userId,
            request.ShippingAddress,
            request.Notes,
            request.Items,
            clearCartAfterOrder: false,
            ct);
    }

    public async Task<OrderResponse> CheckoutCartAsync(int userId, CheckoutCartRequest request, CancellationToken ct = default)
    {
        var cartItems = await db.CartItems
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new OrderItemRequest
            {
                ProductId = c.ProductId,
                Quantity = c.Quantity
            })
            .ToListAsync(ct);

        if (cartItems.Count == 0)
        {
            throw new DomainValidationException("El carrito está vacío; agrega productos antes de confirmar el pedido.");
        }

        return await CreateOrderCoreAsync(
            userId,
            request.ShippingAddress,
            request.Notes,
            cartItems,
            clearCartAfterOrder: true,
            ct);
    }

    private async Task<OrderResponse> CreateOrderCoreAsync(
        int userId,
        string shippingAddress,
        string? notes,
        IEnumerable<OrderItemRequest> rawItems,
        bool clearCartAfterOrder,
        CancellationToken ct)
    {
        var cleanAddress = InputSanitizer.SanitizeText(shippingAddress);
        if (cleanAddress.Length < 8)
        {
            throw new DomainValidationException("La dirección de envío debe tener al menos 8 caracteres válidos.");
        }

        var cleanNotes = string.IsNullOrWhiteSpace(notes) ? null : InputSanitizer.SanitizeText(notes);

        // Agrupa líneas repetidas del mismo producto para validar stock total de forma atómica.
        var requestedQuantities = rawItems
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        if (requestedQuantities.Count == 0 || requestedQuantities.Values.Any(q => q <= 0))
        {
            throw new DomainValidationException("Cada línea del pedido debe tener una cantidad positiva.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var productIds = requestedQuantities.Keys.ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var now = DateTime.UtcNow;
        var orderItems = new List<OrderItem>(requestedQuantities.Count);
        decimal totalAmount = 0m;

        foreach (var (productId, quantity) in requestedQuantities)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                throw new NotFoundException($"El producto con ID {productId} no existe.");
            }

            if (!product.IsActive)
            {
                throw new DomainValidationException($"El producto '{product.Name}' no está activo para la venta.");
            }

            if (product.Stock < quantity)
            {
                throw new ConflictException(
                    $"Stock insuficiente para '{product.Name}'. Disponible: {product.Stock}, solicitado: {quantity}.");
            }

            product.Stock -= quantity;
            product.UpdatedAtUtc = now;

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = quantity,
                UnitPrice = product.Price
            });

            totalAmount += product.Price * quantity;
        }

        var order = new Order
        {
            OrderNumber = $"ORD-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            UserId = userId,
            Status = OrderStatus.Pending,
            ShippingAddress = cleanAddress,
            Notes = cleanNotes,
            TotalAmount = totalAmount,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Items = orderItems
        };

        db.Orders.Add(order);

        if (clearCartAfterOrder)
        {
            var userCart = await db.CartItems.Where(c => c.UserId == userId).ToListAsync(ct);
            db.CartItems.RemoveRange(userCart);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        productCache.InvalidateAll();
        logger.LogInformation(
            "Pedido {OrderNumber} creado para usuario {UserId} por un total de {TotalAmount}.",
            order.OrderNumber,
            userId,
            totalAmount);

        return await GetOrderResponseProjectedAsync(order.Id, ct)
            ?? throw new InvalidOperationException("No se pudo recuperar el pedido recién creado.");
    }

    public async Task<PagedResult<OrderResponse>> GetOrdersAsync(
        int currentUserId,
        bool isAdmin,
        OrderStatus? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.Orders.AsNoTracking();

        if (!isAdmin)
        {
            query = query.Where(o => o.UserId == currentUserId);
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await ProjectToResponses(
                query.OrderByDescending(o => o.CreatedAtUtc)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize))
            .ToListAsync(ct);

        return new PagedResult<OrderResponse>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<OrderResponse> GetOrderByIdAsync(
        int orderId,
        int currentUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var order = await GetOrderResponseProjectedAsync(orderId, ct)
            ?? throw new NotFoundException($"Pedido {orderId} no encontrado.");

        if (!isAdmin && order.UserId != currentUserId)
        {
            throw new ForbiddenException("No tienes permiso para consultar pedidos de otros usuarios.");
        }

        return order;
    }

    public async Task<OrderResponse> UpdateOrderStatusAsync(
        int orderId,
        OrderStatus newStatus,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException($"Pedido {orderId} no encontrado.");

        if (!IsValidTransition(order.Status, newStatus))
        {
            throw new ConflictException($"Transición inválida de '{order.Status}' a '{newStatus}'.");
        }

        var now = DateTime.UtcNow;
        if (newStatus == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled)
        {
            await RestoreStockAsync(order.Items, now, ct);
        }

        order.Status = newStatus;
        order.UpdatedAtUtc = now;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        if (newStatus == OrderStatus.Cancelled)
        {
            productCache.InvalidateAll();
        }

        return await GetOrderResponseProjectedAsync(order.Id, ct)
            ?? throw new InvalidOperationException("No se pudo recuperar el pedido actualizado.");
    }

    public async Task<OrderResponse> CancelOrderAsync(
        int orderId,
        int currentUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException($"Pedido {orderId} no encontrado.");

        if (!isAdmin && order.UserId != currentUserId)
        {
            throw new ForbiddenException("No tienes permiso para cancelar pedidos de otros usuarios.");
        }

        if (order.Status is OrderStatus.Shipped or OrderStatus.Cancelled)
        {
            throw new ConflictException($"Un pedido en estado '{order.Status}' no puede cancelarse.");
        }

        var now = DateTime.UtcNow;
        await RestoreStockAsync(order.Items, now, ct);

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAtUtc = now;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        productCache.InvalidateAll();

        return await GetOrderResponseProjectedAsync(order.Id, ct)
            ?? throw new InvalidOperationException("No se pudo recuperar el pedido cancelado.");
    }

    private async Task RestoreStockAsync(ICollection<OrderItem> items, DateTime now, CancellationToken ct)
    {
        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var item in items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
            {
                product.Stock += item.Quantity;
                product.UpdatedAtUtc = now;
            }
        }
    }

    private static bool IsValidTransition(OrderStatus current, OrderStatus next) => (current, next) switch
    {
        (OrderStatus.Pending, OrderStatus.Confirmed) => true,
        (OrderStatus.Pending, OrderStatus.Cancelled) => true,
        (OrderStatus.Confirmed, OrderStatus.Shipped) => true,
        (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
        _ => false
    };

    private Task<OrderResponse?> GetOrderResponseProjectedAsync(int orderId, CancellationToken ct) =>
        ProjectToResponses(db.Orders.AsNoTracking().Where(o => o.Id == orderId))
            .FirstOrDefaultAsync(ct);

    private static IQueryable<OrderResponse> ProjectToResponses(IQueryable<Order> query) =>
        query.Select(o => new OrderResponse(
            o.Id,
            o.OrderNumber,
            o.UserId,
            o.User.Username,
            o.Status,
            o.ShippingAddress,
            o.Notes,
            o.TotalAmount,
            o.CreatedAtUtc,
            o.UpdatedAtUtc,
            o.Items.Select(i => new OrderItemResponse(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice,
                i.UnitPrice * i.Quantity)).ToList()));
}
