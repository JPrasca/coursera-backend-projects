using Microsoft.EntityFrameworkCore;

namespace CRUDWithMySQL.Models;

public class ApplicationDbContext : DbContext
{
    public DbSet<Product> Products { get; set; }

    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseMySql("Server=localhost;Database=ProductDB;User=root;Password=password;", new MySqlServerVersion(new Version(8, 0, 0)));
    }
}
