using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeVault.API.Data;
using SafeVault.API.Models;
using SafeVault.API.Services;

namespace SafeVault.API.Controllers;

/// <summary>
/// Bóveda personal protegida por autenticación JWT y control de propiedad de recursos (anti-IDOR).
/// </summary>
[ApiController]
[Route("api/vault")]
[Authorize(Roles = $"{Roles.Admin},{Roles.User}")]
public class VaultController(
    ISafeVaultRepository repository,
    IInputSanitizer sanitizer) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMyItemsAsync()
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { error = "Token de usuario inválido." });
        }

        var items = await repository.GetVaultItemsByUserAsync(userId);
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> CreateItemAsync([FromBody] CreateVaultItemRequest request)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { error = "Token de usuario inválido." });
        }

        var titleCheck = sanitizer.ValidateSafeText(request.Title, "Title", minLength: 1, maxLength: 120);
        if (!titleCheck.IsValid)
        {
            return BadRequest(new { error = titleCheck.ErrorMessage });
        }

        var contentCheck = sanitizer.ValidateSafeText(request.SecretContent, "SecretContent", minLength: 1, maxLength: 1000);
        if (!contentCheck.IsValid)
        {
            return BadRequest(new { error = contentCheck.ErrorMessage });
        }

        var itemId = await repository.CreateVaultItemAsync(
            userId,
            titleCheck.SanitizedValue,
            contentCheck.SanitizedValue);

        return Created($"/api/vault/{itemId}", new VaultItemDto(
            itemId,
            titleCheck.SanitizedValue,
            contentCheck.SanitizedValue,
            DateTime.UtcNow));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteItemAsync(int id)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { error = "Token de usuario inválido." });
        }

        var existing = await repository.GetVaultItemByIdAsync(id);
        if (existing is null)
        {
            return NotFound(new { error = "Elemento no encontrado." });
        }

        if (existing.UserId != userId)
        {
            return Forbid();
        }

        await repository.DeleteVaultItemAsync(id, userId);
        return NoContent();
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out userId);
    }
}
