namespace SafeVault.API.Models;

/// <summary>
/// Representa un usuario registrado en SafeVault con credenciales hasheadas y rol RBAC.
/// </summary>
public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.User;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Roles permitidos para el control de acceso basado en roles (RBAC).
/// </summary>
public static class Roles
{
    public const string Admin = "admin";
    public const string User = "user";

    public static readonly IReadOnlySet<string> ValidRoles =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Admin, User };
}
