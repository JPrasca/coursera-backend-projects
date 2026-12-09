using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace SafeVault.Tests.Helpers;

/// <summary>
/// Fábrica de servidor de pruebas con base de datos SQLite temporal aislada por ejecución.
/// </summary>
public class SafeVaultWebFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } =
        Path.Combine(Path.GetTempPath(), $"safevault_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:SafeVaultDb", $"Data Source={DatabasePath}");
        builder.UseSetting("Jwt:Key", "SafeVault-Integration-Test-Key-With-32Plus-Bytes!");
        builder.UseSetting("Jwt:Issuer", "SafeVault.API");
        builder.UseSetting("Jwt:Audience", "SafeVault.Clients");
        builder.UseSetting("Jwt:ExpiresMinutes", "30");
        builder.UseSetting("SeedAdmin:Enabled", "true");
        builder.UseSetting("SeedAdmin:Username", "safevault_admin");
        builder.UseSetting("SeedAdmin:Email", "admin@safevault.local");
        builder.UseSetting("SeedAdmin:Password", "AdminSafe!2026");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(DatabasePath))
        {
            try
            {
                File.Delete(DatabasePath);
            }
            catch (IOException)
            {
                // Ignora bloqueos transitorios de SQLite en limpieza de archivos temporales.
            }
        }
    }
}
