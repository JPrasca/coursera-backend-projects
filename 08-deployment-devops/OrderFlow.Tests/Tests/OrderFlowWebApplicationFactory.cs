using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using OrderFlow.API.DTOs;

namespace OrderFlow.Tests.Tests;

public sealed class OrderFlowWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly bool _ownsDbFile;
    public string DbPath { get; }

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public OrderFlowWebApplicationFactory(string? existingDbPath = null)
    {
        if (string.IsNullOrWhiteSpace(existingDbPath))
        {
            DbPath = Path.Combine(Path.GetTempPath(), $"orderflow_test_{Guid.NewGuid():N}.db");
            _ownsDbFile = true;
        }
        else
        {
            DbPath = existingDbPath;
            _ownsDbFile = false;
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:OrderFlowDb"] = $"Data Source={DbPath}",
                ["Jwt:Key"] = "OrderFlow_Integration_Test_Signing_Key_2026!",
                ["Jwt:Issuer"] = "OrderFlow.API",
                ["Jwt:Audience"] = "OrderFlow.Clients",
                ["Jwt:ExpiresMinutes"] = "60",
                ["SeedAdmin:Enabled"] = "true",
                ["SeedAdmin:Username"] = "orderflow_admin",
                ["SeedAdmin:Email"] = "admin@orderflow.local",
                ["SeedAdmin:Password"] = "AdminTest123!"
            });
        });
    }

    public async Task<AuthResponse> RegisterCustomerAsync(
        HttpClient client,
        string username,
        string email,
        string password = "CustomerPass123!")
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Username = username,
            Email = email,
            Password = password
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions))!;
    }

    public async Task<AuthResponse> LoginAsync(HttpClient client, string usernameOrEmail, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            UsernameOrEmail = usernameOrEmail,
            Password = password
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions))!;
    }

    public HttpClient CreateAuthenticatedClient(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _ownsDbFile)
        {
            TryDeleteFile(DbPath);
            TryDeleteFile($"{DbPath}-wal");
            TryDeleteFile($"{DbPath}-shm");
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignorar bloqueos residuales al limpiar archivos temporales de prueba.
        }
    }
}
