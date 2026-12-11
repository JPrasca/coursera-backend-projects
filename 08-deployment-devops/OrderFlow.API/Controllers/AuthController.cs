using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderFlow.API.Data;
using OrderFlow.API.DTOs;
using OrderFlow.API.Models;
using OrderFlow.API.Services;

namespace OrderFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    OrderFlowDbContext db,
    IPasswordService passwordService,
    IJwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken ct)
    {
        var normalizedUsername = request.Username.Trim();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var exists = await db.Users
            .AsNoTracking()
            .AnyAsync(u => u.Username == normalizedUsername || u.Email == normalizedEmail, ct);

        if (exists)
        {
            throw new ConflictException("Ya existe una cuenta registrada con ese nombre de usuario o correo.");
        }

        var user = new User
        {
            Username = normalizedUsername,
            Email = normalizedEmail,
            PasswordHash = passwordService.HashPassword(request.Password),
            Role = UserRoles.Customer,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        var (token, expiresAt) = jwtTokenService.GenerateToken(user);
        var profile = new UserProfileResponse(user.Id, user.Username, user.Email, user.Role, user.CreatedAtUtc);

        return CreatedAtAction(nameof(Me), new AuthResponse(token, expiresAt, profile));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var identifier = request.UsernameOrEmail.Trim();
        var lowered = identifier.ToLowerInvariant();

        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == identifier || u.Email == lowered, ct);

        if (user is null || !passwordService.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Credenciales inválidas." });
        }

        var (token, expiresAt) = jwtTokenService.GenerateToken(user);
        var profile = new UserProfileResponse(user.Id, user.Username, user.Email, user.Role, user.CreatedAtUtc);

        return Ok(new AuthResponse(token, expiresAt, profile));
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileResponse>> Me(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var profile = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserProfileResponse(u.Id, u.Username, u.Email, u.Role, u.CreatedAtUtc))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Usuario no encontrado.");

        return Ok(profile);
    }
}
