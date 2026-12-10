using Microsoft.EntityFrameworkCore;
using WarehouseX.App.Models;

namespace WarehouseX.App.Data;

/// <summary>
/// Contexto de Entity Framework Core para WarehouseX.
/// Mapea las entidades C# (Product, Order) al esquema SQL (Products, Orders) de las actividades.
/// </summary>
public class WarehouseDbContext : DbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    public WarehouseDbContext(DbContextOptions<WarehouseDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("ProductID");
            entity.Property(p => p.Name).HasColumnName("ProductName").IsRequired();
            entity.Property(p => p.Category).HasColumnName("Category").IsRequired();
            entity.Property(p => p.Stock).HasColumnName("Stock").IsRequired();
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(o => o.Id);

            entity.Property(o => o.Id).HasColumnName("OrderID");
            entity.Property(o => o.ProductId).HasColumnName("ProductID").IsRequired();
            entity.Property(o => o.Quantity).HasColumnName("Quantity").IsRequired();
            entity.Property(o => o.OrderDate).HasColumnName("OrderDate").IsRequired();

            entity.HasOne(o => o.Product)
                  .WithMany(p => p.Orders)
                  .HasForeignKey(o => o.ProductId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
