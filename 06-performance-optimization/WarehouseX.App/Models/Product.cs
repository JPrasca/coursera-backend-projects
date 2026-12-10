namespace WarehouseX.App.Models;

/// <summary>
/// Representa un producto en el inventario de WarehouseX.
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int Stock { get; set; }

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
