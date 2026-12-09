using System.Net.Mail;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using SafeVault.API.Models;

namespace SafeVault.API.Services;

public interface IInputSanitizer
{
    ValidationResult ValidateUsername(string? username);
    ValidationResult ValidateEmail(string? email);
    ValidationResult ValidatePassword(string? password);
    ValidationResult ValidateSafeText(string? input, string fieldName, int minLength = 1, int maxLength = 500);
    string SanitizeForHtmlOutput(string? input);
    bool ContainsXssPayload(string? input);
    bool ContainsSqlInjectionPattern(string? input);
}

/// <summary>
/// Provee validación estricta por lista blanca, detección de XSS/SQLi y codificación HTML segura.
/// </summary>
public partial class InputSanitizer : IInputSanitizer
{
    private readonly HtmlEncoder _htmlEncoder = HtmlEncoder.Default;

    [GeneratedRegex(@"^[a-zA-Z0-9._-]{3,50}$", RegexOptions.Compiled)]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9\s]).{8,128}$", RegexOptions.Compiled)]
    private static partial Regex StrongPasswordRegex();

    [GeneratedRegex(@"(<\s*/?\s*(script|iframe|object|embed|svg|style|link|meta|form)|javascript\s*:|vbscript\s*:|data\s*:\s*text/html|on\w+\s*=)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex XssPatternRegex();

    [GeneratedRegex(@"(\b(union\s+select|drop\s+table|insert\s+into|delete\s+from|update\s+\w+\s+set|exec\s*\(|xp_cmdshell)\b|--|/\*|\*/|;\s*(drop|delete|insert|update|select)|'\s*or\s*'?\d+'?\s*=\s*'?\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SqlInjectionPatternRegex();

    public ValidationResult ValidateUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return new ValidationResult(false, "El nombre de usuario es obligatorio.");
        }

        var trimmed = username.Trim();
        if (ContainsXssPayload(trimmed) || ContainsSqlInjectionPattern(trimmed) || !UsernameRegex().IsMatch(trimmed))
        {
            return new ValidationResult(
                false,
                "El nombre de usuario debe tener entre 3 y 50 caracteres y solo puede contener letras, números, '.', '_' o '-'.");
        }

        return new ValidationResult(true, SanitizedValue: trimmed);
    }

    public ValidationResult ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new ValidationResult(false, "El correo electrónico es obligatorio.");
        }

        var trimmed = email.Trim();
        if (trimmed.Length > 100 ||
            trimmed.Any(char.IsControl) ||
            ContainsXssPayload(trimmed) ||
            ContainsSqlInjectionPattern(trimmed))
        {
            return new ValidationResult(false, "El correo electrónico contiene caracteres no válidos o supera el límite permitido.");
        }

        if (!MailAddress.TryCreate(trimmed, out var parsed) ||
            !string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase) ||
            !trimmed.Contains('.'))
        {
            return new ValidationResult(false, "El formato del correo electrónico no es válido.");
        }

        return new ValidationResult(true, SanitizedValue: trimmed.ToLowerInvariant());
    }

    public ValidationResult ValidatePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return new ValidationResult(false, "La contraseña es obligatoria.");
        }

        if (!StrongPasswordRegex().IsMatch(password))
        {
            return new ValidationResult(
                false,
                "La contraseña debe tener entre 8 y 128 caracteres e incluir mayúscula, minúscula, número y carácter especial.");
        }

        return new ValidationResult(true, SanitizedValue: password);
    }

    public ValidationResult ValidateSafeText(string? input, string fieldName, int minLength = 1, int maxLength = 500)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return new ValidationResult(false, $"El campo {fieldName} es obligatorio.");
        }

        var trimmed = input.Trim();
        if (trimmed.Length < minLength || trimmed.Length > maxLength)
        {
            return new ValidationResult(false, $"El campo {fieldName} debe tener entre {minLength} y {maxLength} caracteres.");
        }

        if (ContainsXssPayload(trimmed))
        {
            return new ValidationResult(false, $"El campo {fieldName} contiene contenido potencialmente malicioso (XSS).");
        }

        var encoded = SanitizeForHtmlOutput(trimmed);
        return new ValidationResult(true, SanitizedValue: encoded);
    }

    public string SanitizeForHtmlOutput(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        return _htmlEncoder.Encode(input.Trim());
    }

    public bool ContainsXssPayload(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var decoded = System.Net.WebUtility.HtmlDecode(input);
        return XssPatternRegex().IsMatch(input) || XssPatternRegex().IsMatch(decoded);
    }

    public bool ContainsSqlInjectionPattern(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        return SqlInjectionPatternRegex().IsMatch(input);
    }
}
