using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.API.DTOs;
using OrderFlow.API.Services;

namespace OrderFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class CartController(ICartService cartService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartResponse>> GetCart(CancellationToken ct) =>
        Ok(await cartService.GetCartAsync(User.GetUserId(), ct));

    [HttpPut("items")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartResponse>> UpsertItem(
        [FromBody] UpsertCartItemRequest request,
        CancellationToken ct) =>
        Ok(await cartService.UpsertItemAsync(User.GetUserId(), request, ct));

    [HttpDelete("items/{productId:int}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartResponse>> RemoveItem(int productId, CancellationToken ct) =>
        Ok(await cartService.RemoveItemAsync(User.GetUserId(), productId, ct));

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClearCart(CancellationToken ct)
    {
        await cartService.ClearCartAsync(User.GetUserId(), ct);
        return NoContent();
    }
}
