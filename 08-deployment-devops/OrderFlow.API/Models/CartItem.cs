namespace OrderFlow.API.Models;

/// <summary>
/// Persiste el carrito del usuario en base de datos para conservar el estado entre sesiones.
/// </summary>
public sealed class CartItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
