using Microsoft.EntityFrameworkCore;
using OrderFlow.API.Models;
using OrderFlow.API.Services;

namespace OrderFlow.API.Data;

public static class DatabaseSeeder
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        var db = services.GetRequiredService<OrderFlowDbContext>();
        await db.Database.EnsureCreatedAsync();

        // Habilita WAL en SQLite para mejorar lecturas concurrentes durante picos de tráfico.
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");

        if (!await db.Products.AnyAsync())
        {
            var now = DateTime.UtcNow;
            db.Products.AddRange(
                new Product
                {
                    Sku = "TECH-KB-001",
                    Name = "Teclado Mecánico Keychron K2",
                    Category = "Periféricos",
                    Description = "Teclado compacto inalámbrico con switches táctiles.",
                    Price = 89.99m,
                    Stock = 35,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new Product
                {
                    Sku = "TECH-MS-002",
                    Name = "Mouse Ergonómico MX Master",
                    Category = "Periféricos",
                    Description = "Mouse inalámbrico de alta precisión para productividad.",
                    Price = 99.50m,
                    Stock = 24,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new Product
                {
                    Sku = "TECH-MN-003",
                    Name = "Monitor 27\" QHD IPS",
                    Category = "Monitores",
                    Description = "Panel IPS 2560x1440 con soporte USB-C.",
                    Price = 329.00m,
                    Stock = 12,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new Product
                {
                    Sku = "TECH-HD-004",
                    Name = "SSD NVMe 1TB Gen4",
                    Category = "Almacenamiento",
                    Description = "Unidad de estado sólido M.2 de alta velocidad.",
                    Price = 114.90m,
                    Stock = 40,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                },
                new Product
                {
                    Sku = "TECH-HB-005",
                    Name = "Docking Station USB-C 8-en-1",
                    Category = "Accesorios",
                    Description = "Concentrador HDMI 4K, Ethernet Gigabit y carga PD 100W.",
                    Price = 59.99m,
                    Stock = 50,
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                }
            );
            await db.SaveChangesAsync();
            logger.LogInformation("Catálogo inicial sembrado con 5 productos.");
        }

        var seedAdminEnabled = configuration.GetValue<bool>("SeedAdmin:Enabled");
        if (!seedAdminEnabled)
        {
            return;
        }

        var adminPassword = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning(
                "SeedAdmin está habilitado pero 'SeedAdmin:Password' no está configurado; se omite la creación automática del administrador.");
            return;
        }

        var username = configuration["SeedAdmin:Username"] ?? "orderflow_admin";
        var email = configuration["SeedAdmin:Email"] ?? "admin@orderflow.local";

        var adminExists = await db.Users.AnyAsync(u => u.Username == username || u.Email == email);
        if (!adminExists)
        {
            var passwordService = services.GetRequiredService<IPasswordService>();
            db.Users.Add(new User
            {
                Username = username,
                Email = email,
                PasswordHash = passwordService.HashPassword(adminPassword),
                Role = UserRoles.Admin,
                CreatedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Usuario administrador inicial '{Username}' creado.", username);
        }
    }
}
