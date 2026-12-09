using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeVault.API.Data;
using SafeVault.API.Models;
using SafeVault.API.Services;

namespace SafeVault.API.Controllers;

/// <summary>
/// Endpoints de autenticación: registro, inicio de sesión con BCrypt + JWT y perfil autenticado.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController(
    ISafeVaultRepository repository,
    IInputSanitizer sanitizer,
    IPasswordService passwordService,
    IJwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> RegisterAsync([FromBody] RegisterRequest request)
    {
        var usernameCheck = sanitizer.ValidateUsername(request.Username);
        if (!usernameCheck.IsValid)
        {
            return BadRequest(new { error = usernameCheck.ErrorMessage });
        }

        var emailCheck = sanitizer.ValidateEmail(request.Email);
        if (!emailCheck.IsValid)
        {
            return BadRequest(new { error = emailCheck.ErrorMessage });
        }

        var passwordCheck = sanitizer.ValidatePassword(request.Password);
        if (!passwordCheck.IsValid)
        {
            return BadRequest(new { error = passwordCheck.ErrorMessage });
        }

        if (await repository.GetUserByUsernameAsync(usernameCheck.SanitizedValue) is not null ||
            await repository.GetUserByEmailAsync(emailCheck.SanitizedValue) is not null)
        {
            return Conflict(new { error = "El nombre de usuario o correo ya está en uso." });
        }

        var passwordHash = passwordService.HashPassword(passwordCheck.SanitizedValue);
        var userId = await repository.CreateUserAsync(
            usernameCheck.SanitizedValue,
            emailCheck.SanitizedValue,
            passwordHash,
            Roles.User);

        var createdUser = await repository.GetUserByIdAsync(userId)
            ?? throw new InvalidOperationException("No se pudo recuperar el usuario recién creado.");

        var (token, expiresAt) = jwtTokenService.GenerateToken(createdUser);
        return Created("/api/auth/me", new AuthResponse(
            token,
            createdUser.Username,
            createdUser.Email,
            createdUser.Role,
            expiresAt));
    }

    [HttpPost("login")]
    public async Task<IActionResult> LoginAsync([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new { error = "Credenciales inválidas." });
        }

        var usernameCheck = sanitizer.ValidateUsername(request.Username);
        if (!usernameCheck.IsValid)
        {
            return Unauthorized(new { error = "Credenciales inválidas." });
        }

        var user = await repository.GetUserByUsernameAsync(usernameCheck.SanitizedValue);
        if (user is null || !passwordService.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { error = "Credenciales inválidas." });
        }

        var (token, expiresAt) = jwtTokenService.GenerateToken(user);
        return Ok(new AuthResponse(token, user.Username, user.Email, user.Role, expiresAt));
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var username = User.FindFirstValue(ClaimTypes.Name);
        var email = User.FindFirstValue(ClaimTypes.Email);
        var role = User.FindFirstValue(ClaimTypes.Role);

        return Ok(new
        {
            userId,
            username = sanitizer.SanitizeForHtmlOutput(username),
            email = sanitizer.SanitizeForHtmlOutput(email),
            role
        });
    }
}
