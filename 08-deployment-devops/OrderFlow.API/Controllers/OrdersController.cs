using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.API.DTOs;
using OrderFlow.API.Models;
using OrderFlow.API.Services;

namespace OrderFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderResponse>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken ct)
    {
        var order = await orderService.CreateOrderAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
    }

    [HttpPost("checkout")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderResponse>> CheckoutCart(
        [FromBody] CheckoutCartRequest request,
        CancellationToken ct)
    {
        var order = await orderService.CheckoutCartAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrderResponse>>> GetOrders(
        [FromQuery] OrderStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await orderService.GetOrdersAsync(
            User.GetUserId(),
            User.IsAdmin(),
            status,
            page,
            pageSize,
            ct);

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponse>> GetOrderById(int id, CancellationToken ct) =>
        Ok(await orderService.GetOrderByIdAsync(id, User.GetUserId(), User.IsAdmin(), ct));

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponse>> UpdateStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken ct) =>
        Ok(await orderService.UpdateOrderStatusAsync(id, request.Status, ct));

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponse>> CancelOrder(int id, CancellationToken ct) =>
        Ok(await orderService.CancelOrderAsync(id, User.GetUserId(), User.IsAdmin(), ct));
}
