using System.Net;
using System.Net.Http.Json;
using OrderFlow.API.DTOs;
using OrderFlow.API.Models;

namespace OrderFlow.Tests.Tests;

[TestFixture]
public sealed class AuthAndRbacTests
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
    public async Task Register_AssignsCustomerRole_AndRejectsDuplicates()
    {
        var auth = await _factory.RegisterCustomerAsync(_client, "ana_gomez", "ana@example.com");

        Assert.That(auth.Token, Is.Not.Empty);
        Assert.That(auth.User.Role, Is.EqualTo(UserRoles.Customer));

        var duplicateResponse = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Username = "ana_gomez",
            Email = "otra@example.com",
            Password = "CustomerPass123!"
        });

        Assert.That(duplicateResponse.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized()
    {
        await _factory.RegisterCustomerAsync(_client, "luis_perez", "luis@example.com");

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            UsernameOrEmail = "luis_perez",
            Password = "WrongPassword!"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Rbac_CustomerCannotManageProducts_WhileAdminCan()
    {
        var customerAuth = await _factory.RegisterCustomerAsync(_client, "cliente1", "c1@example.com");
        using var customerClient = _factory.CreateAuthenticatedClient(customerAuth.Token);

        var forbiddenCreate = await customerClient.PostAsJsonAsync("/api/products", new CreateProductRequest
        {
            Sku = "TEST-NEW-01",
            Name = "Webcam HD",
            Category = "Periféricos",
            Description = "Cámara 1080p",
            Price = 49.99m,
            Stock = 10
        });
        Assert.That(forbiddenCreate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        var adminAuth = await _factory.LoginAsync(_client, "orderflow_admin", "AdminTest123!");
        using var adminClient = _factory.CreateAuthenticatedClient(adminAuth.Token);

        var allowedCreate = await adminClient.PostAsJsonAsync("/api/products", new CreateProductRequest
        {
            Sku = "TEST-NEW-01",
            Name = "Webcam HD",
            Category = "Periféricos",
            Description = "Cámara 1080p",
            Price = 49.99m,
            Stock = 10
        });
        Assert.That(allowedCreate.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task AntiIdor_CustomerCannotAccessOrCancelAnotherCustomersOrder()
    {
        var customerA = await _factory.RegisterCustomerAsync(_client, "cliente_a", "a@example.com");
        var customerB = await _factory.RegisterCustomerAsync(_client, "cliente_b", "b@example.com");

        using var clientA = _factory.CreateAuthenticatedClient(customerA.Token);
        using var clientB = _factory.CreateAuthenticatedClient(customerB.Token);

        var createResp = await clientA.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            ShippingAddress = "Calle Sol 456, Madrid",
            Items = [new OrderItemRequest { ProductId = 1, Quantity = 1 }]
        });
        Assert.That(createResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var createdOrder = (await createResp.Content.ReadFromJsonAsync<OrderResponse>(
            OrderFlowWebApplicationFactory.JsonOptions))!;

        var getByB = await clientB.GetAsync($"/api/orders/{createdOrder.Id}");
        var cancelByB = await clientB.PostAsync($"/api/orders/{createdOrder.Id}/cancel", null);
        var listByB = await clientB.GetFromJsonAsync<PagedResult<OrderResponse>>(
            "/api/orders", OrderFlowWebApplicationFactory.JsonOptions);

        Assert.That(getByB.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(cancelByB.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(listByB!.TotalCount, Is.EqualTo(0));

        var adminAuth = await _factory.LoginAsync(_client, "orderflow_admin", "AdminTest123!");
        using var adminClient = _factory.CreateAuthenticatedClient(adminAuth.Token);
        var getByAdmin = await adminClient.GetAsync($"/api/orders/{createdOrder.Id}");
        Assert.That(getByAdmin.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
