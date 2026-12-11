using System.Net.Http.Json;
using OrderFlow.API.DTOs;
using OrderFlow.API.Services;

namespace OrderFlow.Tests.Tests;

[TestFixture]
public sealed class CachingAndPerformanceTests
{
    private OrderFlowWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new OrderFlowWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task ProductCatalog_CachesReads_AndInvalidatesOnWrite()
    {
        var adminAuth = await _factory.LoginAsync(_client, "orderflow_admin", "AdminTest123!");
        using var adminClient = _factory.CreateAuthenticatedClient(adminAuth.Token);

        var firstPage = await _client.GetFromJsonAsync<PagedResult<ProductResponse>>(
            "/api/products?page=1&pageSize=3", OrderFlowWebApplicationFactory.JsonOptions);
        var statsAfterMiss = await adminClient.GetFromJsonAsync<CacheStats>(
            "/api/products/cache-stats", OrderFlowWebApplicationFactory.JsonOptions);

        Assert.That(firstPage!.Items.Count, Is.EqualTo(3));
        Assert.That(firstPage.TotalCount, Is.EqualTo(5));
        Assert.That(firstPage.TotalPages, Is.EqualTo(2));
        Assert.That(statsAfterMiss!.Misses, Is.EqualTo(1));
        Assert.That(statsAfterMiss.Hits, Is.EqualTo(0));

        // Segunda lectura idéntica debe servirse desde IMemoryCache.
        await _client.GetFromJsonAsync<PagedResult<ProductResponse>>(
            "/api/products?page=1&pageSize=3", OrderFlowWebApplicationFactory.JsonOptions);
        var statsAfterHit = await adminClient.GetFromJsonAsync<CacheStats>(
            "/api/products/cache-stats", OrderFlowWebApplicationFactory.JsonOptions);

        Assert.That(statsAfterHit!.Hits, Is.EqualTo(1));

        // Crear un producto nuevo invalida la versión de caché en O(1).
        var createResp = await adminClient.PostAsJsonAsync("/api/products", new CreateProductRequest
        {
            Sku = "TECH-CAM-006",
            Name = "AAA Cámara Web 4K",
            Category = "Periféricos",
            Description = "Cámara profesional",
            Price = 149.00m,
            Stock = 15
        });
        createResp.EnsureSuccessStatusCode();

        var statsAfterInvalidation = await adminClient.GetFromJsonAsync<CacheStats>(
            "/api/products/cache-stats", OrderFlowWebApplicationFactory.JsonOptions);
        var refreshedPage = await _client.GetFromJsonAsync<PagedResult<ProductResponse>>(
            "/api/products?page=1&pageSize=3", OrderFlowWebApplicationFactory.JsonOptions);

        Assert.That(statsAfterInvalidation!.Version, Is.GreaterThan(statsAfterHit.Version));
        Assert.That(refreshedPage!.TotalCount, Is.EqualTo(6));
        Assert.That(refreshedPage.Items[0].Sku, Is.EqualTo("TECH-CAM-006"));
    }

    [Test]
    public async Task CreatingOrder_InvalidatesProductDetailCache_SoUpdatedStockIsVisible()
    {
        var before = await _client.GetFromJsonAsync<ProductResponse>(
            "/api/products/1", OrderFlowWebApplicationFactory.JsonOptions);
        Assert.That(before!.Stock, Is.EqualTo(35));

        var customer = await _factory.RegisterCustomerAsync(_client, "buyer_cache", "buyer@example.com");
        using var customerClient = _factory.CreateAuthenticatedClient(customer.Token);

        var orderResp = await customerClient.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            ShippingAddress = "Av. Siempre Viva 742",
            Items = [new OrderItemRequest { ProductId = 1, Quantity = 5 }]
        });
        orderResp.EnsureSuccessStatusCode();

        var after = await _client.GetFromJsonAsync<ProductResponse>(
            "/api/products/1", OrderFlowWebApplicationFactory.JsonOptions);
        Assert.That(after!.Stock, Is.EqualTo(30));
    }
}
