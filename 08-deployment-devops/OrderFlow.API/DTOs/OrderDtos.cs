using System.ComponentModel.DataAnnotations;
using OrderFlow.API.Models;

namespace OrderFlow.API.DTOs;

public sealed record OrderItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "ProductId inválido.")]
    public int ProductId { get; init; }

    [Range(1, 500, ErrorMessage = "La cantidad debe estar entre 1 y 500.")]
    public int Quantity { get; init; }
}

public sealed record CreateOrderRequest
{
    [Required(ErrorMessage = "La dirección de envío es obligatoria.")]
    [StringLength(250, MinimumLength = 8, ErrorMessage = "La dirección de envío debe tener entre 8 y 250 caracteres.")]
    public string ShippingAddress { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Notes { get; init; }

    [Required]
    [MinLength(1, ErrorMessage = "El pedido debe incluir al menos un producto.")]
    public List<OrderItemRequest> Items { get; init; } = [];
}

public sealed record CheckoutCartRequest
{
    [Required(ErrorMessage = "La dirección de envío es obligatoria.")]
    [StringLength(250, MinimumLength = 8, ErrorMessage = "La dirección de envío debe tener entre 8 y 250 caracteres.")]
    public string ShippingAddress { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Notes { get; init; }
}

public sealed record UpdateOrderStatusRequest
{
    [Required]
    public OrderStatus Status { get; init; }
}

public sealed record OrderItemResponse(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);

public sealed record OrderResponse(
    int Id,
    string OrderNumber,
    int UserId,
    string CustomerUsername,
    OrderStatus Status,
    string ShippingAddress,
    string? Notes,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<OrderItemResponse> Items);
