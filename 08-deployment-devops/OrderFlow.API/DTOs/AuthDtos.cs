using System.ComponentModel.DataAnnotations;

namespace OrderFlow.API.DTOs;

public sealed record RegisterRequest
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    [StringLength(40, MinimumLength = 3, ErrorMessage = "El usuario debe tener entre 3 y 40 caracteres.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "El usuario solo puede contener letras, números, puntos, guiones y guiones bajos.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El formato del correo electrónico no es válido.")]
    [StringLength(120)]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record LoginRequest
{
    [Required(ErrorMessage = "El usuario o correo es obligatorio.")]
    [StringLength(120, MinimumLength = 3)]
    public string UsernameOrEmail { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 1)]
    public string Password { get; init; } = string.Empty;
}

public sealed record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    UserProfileResponse User);

public sealed record UserProfileResponse(
    int Id,
    string Username,
    string Email,
    string Role,
    DateTime CreatedAtUtc);
