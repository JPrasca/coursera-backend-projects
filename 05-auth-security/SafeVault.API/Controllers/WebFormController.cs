using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using SafeVault.API.Data;
using SafeVault.API.Models;
using SafeVault.API.Services;

namespace SafeVault.API.Controllers;

/// <summary>
/// Gestiona el envío seguro del formulario web de SafeVault (Actividad 1).
/// </summary>
[Route("")]
public class WebFormController(
    ISafeVaultRepository repository,
    IInputSanitizer sanitizer,
    IPasswordService passwordService) : ControllerBase
{
    [HttpPost("submit")]
    public async Task<IActionResult> SubmitAsync()
    {
        string? username;
        string? email;

        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync();
            username = form["username"];
            email = form["email"];
        }
        else
        {
            var body = await Request.ReadFromJsonAsync<SubmitFormRequest>();
            username = body?.Username;
            email = body?.Email;
        }

        var usernameCheck = sanitizer.ValidateUsername(username);
        if (!usernameCheck.IsValid)
        {
            return BadRequest(new { error = usernameCheck.ErrorMessage });
        }

        var emailCheck = sanitizer.ValidateEmail(email);
        if (!emailCheck.IsValid)
        {
            return BadRequest(new { error = emailCheck.ErrorMessage });
        }

        if (await repository.GetUserByUsernameAsync(usernameCheck.SanitizedValue) is not null ||
            await repository.GetUserByEmailAsync(emailCheck.SanitizedValue) is not null)
        {
            return Conflict(new { error = "El usuario o correo electrónico ya se encuentra registrado." });
        }

        // Genera una contraseña aleatoria fuerte para registros sin contraseña del formulario básico,
        // evitando cuentas sin hash o accesibles sin autenticación.
        var randomSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)) + "!A1a";
        var placeholderHash = passwordService.HashPassword(randomSecret);

        var userId = await repository.CreateUserAsync(
            usernameCheck.SanitizedValue,
            emailCheck.SanitizedValue,
            placeholderHash,
            Roles.User);

        return Created($"/api/admin/users/{userId}", new
        {
            userId,
            username = sanitizer.SanitizeForHtmlOutput(usernameCheck.SanitizedValue),
            email = sanitizer.SanitizeForHtmlOutput(emailCheck.SanitizedValue),
            message = "Usuario registrado de forma segura."
        });
    }
}
