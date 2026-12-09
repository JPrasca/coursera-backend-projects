using System.Net;
using System.Net.Http.Json;
using SafeVault.API.Data;
using SafeVault.API.Models;
using SafeVault.API.Services;
using SafeVault.Tests.Helpers;

namespace SafeVault.Tests.Tests;

[TestFixture]
public class TestInputValidation
{
    private SafeVaultWebFactory _factory = null!;
    private HttpClient _client = null!;
    private InputSanitizer _sanitizer = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new SafeVaultWebFactory();
        _client = _factory.CreateClient();
        _sanitizer = new InputSanitizer();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task TestForSQLInjection()
    {
        var maliciousPayloads = new[]
        {
            "' OR '1'='1",
            "admin'; DROP TABLE Users;--",
            "1 UNION SELECT Username, PasswordHash FROM Users",
            "test' OR 1=1 --"
        };

        foreach (var payload in maliciousPayloads)
        {
            var usernameValidation = _sanitizer.ValidateUsername(payload);
            Assert.That(usernameValidation.IsValid, Is.False,
                $"El validador de username debe rechazar el payload SQLi: {payload}");

            var response = await _client.PostAsJsonAsync("/submit", new SubmitFormRequest(payload, "attacker@example.com"));
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"El endpoint /submit debe bloquear el payload SQLi: {payload}");
        }

        // Defensa en profundidad: verifica que las consultas parametrizadas traten payloads SQLi como literales
        // sin alterar o destruir la tabla Users en SQLite.
        var dbPath = Path.Combine(Path.GetTempPath(), $"sqli_repo_{Guid.NewGuid():N}.db");
        try
        {
            var repo = new SafeVaultRepository($"Data Source={dbPath}");
            await repo.InitializeDatabaseAsync();
            await repo.CreateUserAsync("valid_user", "valid@example.com", "hash", Roles.User);

            var injectedLookup = await repo.GetUserByUsernameAsync("valid_user' OR '1'='1");
            Assert.That(injectedLookup, Is.Null);

            var dropAttempt = await repo.SearchUsersByUsernameAsync("'; DROP TABLE Users;--");
            Assert.That(dropAttempt, Is.Empty);

            var usersAfterAttack = await repo.GetAllUsersAsync();
            Assert.That(usersAfterAttack, Has.Count.EqualTo(1));
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }

    [Test]
    public async Task TestForXSS()
    {
        var xssPayloads = new[]
        {
            "<script>alert('XSS')</script>",
            "<img src=x onerror=alert(1)>",
            "<svg onload=alert('xss')>",
            "javascript:alert(document.cookie)",
            "<iframe src='https://evil.example'></iframe>"
        };

        foreach (var payload in xssPayloads)
        {
            Assert.That(_sanitizer.ContainsXssPayload(payload), Is.True,
                $"Debe detectarse el patrón XSS: {payload}");

            var textValidation = _sanitizer.ValidateSafeText(payload, "Title");
            Assert.That(textValidation.IsValid, Is.False,
                $"ValidateSafeText debe rechazar el payload XSS: {payload}");

            var response = await _client.PostAsJsonAsync("/submit", new SubmitFormRequest(payload, "xss@example.com"));
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"El endpoint /submit debe rechazar el payload XSS: {payload}");
        }

        var encoded = _sanitizer.SanitizeForHtmlOutput("<script>alert('xss')</script>");
        Assert.That(encoded, Does.Not.Contain("<script>"));
        Assert.That(encoded, Does.Contain("&lt;script&gt;"));
    }

    [TestCase("jprasca", "jprasca@example.com", HttpStatusCode.Created)]
    [TestCase("ab", "ab@example.com", HttpStatusCode.BadRequest)]
    [TestCase("valid_user2", "correo-invalido", HttpStatusCode.BadRequest)]
    public async Task SubmitForm_ValidatesInputsCorrectly(string username, string email, HttpStatusCode expectedStatus)
    {
        var response = await _client.PostAsJsonAsync("/submit", new SubmitFormRequest(username, email));
        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }
}
