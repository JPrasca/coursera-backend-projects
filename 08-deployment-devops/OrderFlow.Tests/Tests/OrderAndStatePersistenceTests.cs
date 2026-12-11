using System.Net;
using System.Net.Http.Json;
using OrderFlow.API.DTOs;
using OrderFlow.API.Models;

namespace OrderFlow.Tests.Tests;

[TestFixture]
public sealed class OrderAndStatePersistenceTests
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
    public async Task CreateOrder_RollsBackTransaction_WhenAnyItemLacksStock()
    {
        var customer = await _factory.RegisterCustomerAsync(_client, "tx_user", "tx@example.com");
        using var customerClient = _factory.CreateAuthenticatedClient(customer.Token);

        // El producto 1 tiene 35 unidades y el producto 3 tiene 12 unidades.
        var failResponse = await customerClient.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            ShippingAddress = "Calle Comercio 900, Lima",
            Items =
            [
                new OrderItemRequest { ProductId = 1, Quantity = 4 },
                new OrderItemRequest { ProductId = 3, Quantity = 99 }
            ]
        });

        Assert.That(failResponse.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

        // El stock del producto 1 debe permanecer intacto gracias al rollback transaccional.
        var product1 = await _client.GetFromJsonAsync<ProductResponse>(
            "/api/products/1", OrderFlowWebApplicationFactory.JsonOptions);
        Assert.That(product1!.Stock, Is.EqualTo(35));
    }

    [Test]
    public async Task OrderLifecycle_ValidTransitionsAndStockRestorationOnCancel()
    {
        var customer = await _factory.RegisterCustomerAsync(_client, "estado_user", "estado@example.com");
        using var customerClient = _factory.CreateAuthenticatedClient(customer.Token);

        var createResp = await customerClient.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            ShippingAddress = "Carrera 15 #80-20, Bogotá",
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 3 }]
        });
        createResp.EnsureSuccessStatusCode();
        var order = (await createResp.Content.ReadFromJsonAsync<OrderResponse>(
            OrderFlowWebApplicationFactory.JsonOptions))!;

        Assert.That(order.Status, Is.EqualTo(OrderStatus.Pending));
        Assert.That(order.TotalAmount, Is.EqualTo(298.50m));

        var adminAuth = await _factory.LoginAsync(_client, "orderflow_admin", "AdminTest123!");
        using var adminClient = _factory.CreateAuthenticatedClient(adminAuth.Token);

        // Transición inválida: Pending -> Shipped directamente debe devolver 409 Conflict.
        var invalidTransition = await adminClient.PatchAsJsonAsync(
            $"/api/orders/{order.Id}/status",
            new UpdateOrderStatusRequest { Status = OrderStatus.Shipped });
        Assert.That(invalidTransition.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

        // Transición válida: Pending -> Confirmed.
        var confirmResp = await adminClient.PatchAsJsonAsync(
            $"/api/orders/{order.Id}/status",
            new UpdateOrderStatusRequest { Status = OrderStatus.Confirmed });
        Assert.That(confirmResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        // Al cancelar el pedido, el stock del producto 2 (24 - 3 = 21) vuelve a 24.
        var cancelResp = await customerClient.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.That(cancelResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var product2 = await _client.GetFromJsonAsync<ProductResponse>(
            "/api/products/2", OrderFlowWebApplicationFactory.JsonOptions);
        Assert.That(product2!.Stock, Is.EqualTo(24));
    }

    [Test]
    public async Task CartAndOrders_PersistAcrossSessionsAndApplicationRestarts()
    {
        // Sesión 1: registro y guardado de carrito.
        var session1Auth = await _factory.RegisterCustomerAsync(
            _client, "persist_user", "persist@example.com", "PersistPass123!");
        using var session1Client = _factory.CreateAuthenticatedClient(session1Auth.Token);

        var upsertResp = await session1Client.PutAsJsonAsync("/api/cart/items", new UpsertCartItemRequest
        {
            ProductId = 5,
            Quantity = 2
        });
        upsertResp.EnsureSuccessStatusCode();

        // Simula nueva sesión (nuevo login): el carrito sigue persistido en SQLite.
        var session2Auth = await _factory.LoginAsync(_client, "persist_user", "PersistPass123!");
        using var session2Client = _factory.CreateAuthenticatedClient(session2Auth.Token);

        var cart = await session2Client.GetFromJsonAsync<CartResponse>(
            "/api/cart", OrderFlowWebApplicationFactory.JsonOptions);
        Assert.That(cart!.Items.Count, Is.EqualTo(1));
        Assert.That(cart.Items[0].ProductId, Is.EqualTo(5));
        Assert.That(cart.Items[0].Quantity, Is.EqualTo(2));

        // Checkout convierte el carrito en pedido y vacía el carrito.
        var checkoutResp = await session2Client.PostAsJsonAsync("/api/orders/checkout", new CheckoutCartRequest
        {
            ShippingAddress = "Av. Insurgentes Sur 1000, CDMX"
        });
        Assert.That(checkoutResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var checkedOutOrder = (await checkoutResp.Content.ReadFromJsonAsync<OrderResponse>(
            OrderFlowWebApplicationFactory.JsonOptions))!;

        var emptyCart = await session2Client.GetFromJsonAsync<CartResponse>(
            "/api/cart", OrderFlowWebApplicationFactory.JsonOptions);
        Assert.That(emptyCart!.Items, Is.Empty);

        // Simula reinicio completo de la aplicación apuntando al mismo archivo SQLite.
        var sharedDbPath = _factory.DbPath;
        using var restartedFactory = new OrderFlowWebApplicationFactory(sharedDbPath);
        using var restartedAnonymous = restartedFactory.CreateClient();
        var reAuth = await restartedFactory.LoginAsync(restartedAnonymous, "persist_user", "PersistPass123!");
        using var restartedClient = restartedFactory.CreateAuthenticatedClient(reAuth.Token);

        var persistedOrder = await restartedClient.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/{checkedOutOrder.Id}", OrderFlowWebApplicationFactory.JsonOptions);
        Assert.That(persistedOrder!.OrderNumber, Is.EqualTo(checkedOutOrder.OrderNumber));
        Assert.That(persistedOrder.TotalAmount, Is.EqualTo(119.98m));
    }
}
