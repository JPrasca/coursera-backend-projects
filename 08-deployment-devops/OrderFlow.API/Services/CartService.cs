using Microsoft.EntityFrameworkCore;
using OrderFlow.API.Data;
using OrderFlow.API.DTOs;
using OrderFlow.API.Models;

namespace OrderFlow.API.Services;

public interface ICartService
{
    Task<CartResponse> GetCartAsync(int userId, CancellationToken ct = default);
    Task<CartResponse> UpsertItemAsync(int userId, UpsertCartItemRequest request, CancellationToken ct = default);
    Task<CartResponse> RemoveItemAsync(int userId, int productId, CancellationToken ct = default);
    Task ClearCartAsync(int userId, CancellationToken ct = default);
}

public sealed class CartService(OrderFlowDbContext db) : ICartService
{
    public async Task<CartResponse> GetCartAsync(int userId, CancellationToken ct = default)
    {
        var items = await db.CartItems
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Product.Name)
            .Select(c => new CartItemResponse(
                c.ProductId,
                c.Product.Sku,
                c.Product.Name,
                c.Product.Price,
                c.Quantity,
                c.Product.Stock,
                c.Product.Price * c.Quantity,
                c.UpdatedAtUtc))
            .ToListAsync(ct);

        var total = items.Sum(i => i.Subtotal);
        return new CartResponse(userId, items, total);
    }

    public async Task<CartResponse> UpsertItemAsync(int userId, UpsertCartItemRequest request, CancellationToken ct = default)
    {
        var product = await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, ct)
            ?? throw new NotFoundException($"Producto {request.ProductId} no encontrado.");

        if (!product.IsActive)
        {
            throw new DomainValidationException($"El producto '{product.Name}' no está disponible.");
        }

        if (product.Stock < request.Quantity)
        {
            throw new ConflictException(
                $"Stock insuficiente para '{product.Name}'. Disponible: {product.Stock}, solicitado: {request.Quantity}.");
        }

        var existing = await db.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == request.ProductId, ct);

        if (existing is null)
        {
            db.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = request.ProductId,
                Quantity = request.Quantity,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            existing.Quantity = request.Quantity;
            existing.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return await GetCartAsync(userId, ct);
    }

    public async Task<CartResponse> RemoveItemAsync(int userId, int productId, CancellationToken ct = default)
    {
        var item = await db.CartItems
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId, ct);

        if (item is not null)
        {
            db.CartItems.Remove(item);
            await db.SaveChangesAsync(ct);
        }

        return await GetCartAsync(userId, ct);
    }

    public async Task ClearCartAsync(int userId, CancellationToken ct = default)
    {
        await db.CartItems
            .Where(c => c.UserId == userId)
            .ExecuteDeleteAsync(ct);
    }
}
