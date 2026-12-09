using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeVault.API.Data;
using SafeVault.API.Models;
using SafeVault.API.Services;

namespace SafeVault.API.Controllers;

/// <summary>
/// Panel de administración protegido exclusivamente para el rol 'admin' (RBAC).
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController(
    ISafeVaultRepository repository,
    IInputSanitizer sanitizer) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardAsync()
    {
        var users = await repository.GetAllUsersAsync();
        return Ok(new
        {
            message = "Bienvenido al panel de administración de SafeVault.",
            totalUsers = users.Count,
            adminsCount = users.Count(u => string.Equals(u.Role, Roles.Admin, StringComparison.OrdinalIgnoreCase))
        });
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsersAsync()
    {
        var users = await repository.GetAllUsersAsync();
        return Ok(users);
    }

    [HttpGet("users/search")]
    public async Task<IActionResult> SearchUsersAsync([FromQuery] string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest(new { error = "El parámetro de búsqueda es obligatorio." });
        }

        if (sanitizer.ContainsSqlInjectionPattern(query) || sanitizer.ContainsXssPayload(query))
        {
            return BadRequest(new { error = "La consulta contiene patrones no permitidos." });
        }

        var results = await repository.SearchUsersByUsernameAsync(query.Trim());
        return Ok(results);
    }

    [HttpPut("users/{id:int}/role")]
    public async Task<IActionResult> UpdateUserRoleAsync(int id, [FromBody] UpdateRoleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Role) || !Roles.ValidRoles.Contains(request.Role.Trim()))
        {
            return BadRequest(new { error = "Rol inválido. Valores permitidos: 'admin', 'user'." });
        }

        var updated = await repository.UpdateUserRoleAsync(id, request.Role.Trim().ToLowerInvariant());
        if (!updated)
        {
            return NotFound(new { error = "Usuario no encontrado." });
        }

        return Ok(new { userId = id, role = request.Role.Trim().ToLowerInvariant(), message = "Rol actualizado correctamente." });
    }
}
