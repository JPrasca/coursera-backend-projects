using System.ComponentModel.DataAnnotations;

namespace OrderFlow.API.DTOs;

public sealed record UpsertCartItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "ProductId inválido.")]
    public int ProductId { get; init; }

    [Range(1, 500, ErrorMessage = "La cantidad debe estar entre 1 y 500.")]
    public int Quantity { get; init; }
}

public sealed record CartItemResponse(
    int ProductId,
    string Sku,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    int AvailableStock,
    decimal Subtotal,
    DateTime UpdatedAtUtc);

public sealed record CartResponse(
    int UserId,
    IReadOnlyList<CartItemResponse> Items,
    decimal TotalAmount);
