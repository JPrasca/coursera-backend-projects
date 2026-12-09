namespace SafeVault.API.Models;

public record SubmitFormRequest(string Username, string Email);

public record RegisterRequest(string Username, string Email, string Password);

public record LoginRequest(string Username, string Password);

public record AuthResponse(string Token, string Username, string Email, string Role, DateTime ExpiresAt);

public record UserSummaryDto(int UserId, string Username, string Email, string Role, DateTime CreatedAt);

public record CreateVaultItemRequest(string Title, string SecretContent);

public record VaultItemDto(int ItemId, string Title, string SecretContent, DateTime CreatedAt);

public record UpdateRoleRequest(string Role);

public record ValidationResult(bool IsValid, string? ErrorMessage = null, string SanitizedValue = "");
