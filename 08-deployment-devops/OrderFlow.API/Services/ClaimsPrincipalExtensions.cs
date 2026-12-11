using System.Security.Claims;
using OrderFlow.API.Models;

namespace OrderFlow.API.Services;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new ForbiddenException("Identidad de usuario no válida en el token.");

        if (!int.TryParse(rawId, out var userId))
        {
            throw new ForbiddenException("Identificador de usuario inválido.");
        }

        return userId;
    }

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(UserRoles.Admin);
}
