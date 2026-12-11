using System.Net;
using System.Net.Http.Json;
using OrderFlow.API.DTOs;

namespace OrderFlow.Tests.Tests;

[TestFixture]
public sealed class ValidationAndSecurityTests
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
    public async Task HealthCheck_AndSecurityHeaders_AreConfigured()
    {
        var response = await _client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Does.Contain("Healthy"));
        Assert.That(body, Does.Contain("sqlite_db"));
        Assert.That(response.Headers.GetValues("X-Content-Type-Options"), Contains.Item("nosniff"));
        Assert.That(response.Headers.GetValues("X-Frame-Options"), Contains.Item("DENY"));
        Assert.That(response.Headers.Contains("Content-Security-Policy"), Is.True);
    }

    [Test]
    public async Task CreateProduct_WithInvalidInputs_ReturnsBadRequest()
    {
        var adminAuth = await _factory.LoginAsync(_client, "orderflow_admin", "AdminTest123!");
        using var adminClient = _factory.CreateAuthenticatedClient(adminAuth.Token);

        var response = await adminClient.PostAsJsonAsync("/api/products", new CreateProductRequest
        {
            Sku = "invalid sku!",
            Name = "A",
            Category = "Periféricos",
            Price = -5m,
            Stock = -1
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task CreateOrder_SanitizesHtmlTagsInShippingAddressAndNotes()
    {
        var auth = await _factory.RegisterCustomerAsync(_client, "carlos_s", "carlos@example.com");
        using var userClient = _factory.CreateAuthenticatedClient(auth.Token);

        var response = await userClient.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            ShippingAddress = "<script>alert(1)</script>Av. Reforma 789",
            Notes = "<b>Dejar en recepción</b>",
            Items = [new OrderItemRequest { ProductId = 1, Quantity = 1 }]
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var order = (await response.Content.ReadFromJsonAsync<OrderResponse>(
            OrderFlowWebApplicationFactory.JsonOptions))!;

        Assert.That(order.ShippingAddress, Does.Not.Contain("<script>"));
        Assert.That(order.ShippingAddress, Is.EqualTo("alert(1)Av. Reforma 789"));
        Assert.That(order.Notes, Is.EqualTo("Dejar en recepción"));
    }
}
