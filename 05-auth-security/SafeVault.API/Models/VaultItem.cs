namespace SafeVault.API.Models;

/// <summary>
/// Elemento confidencial almacenado en la bóveda personal de un usuario.
/// </summary>
public class VaultItem
{
    public int ItemId { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string SecretContent { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
