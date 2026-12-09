using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeVault.API.Models;
using SafeVault.Tests.Helpers;

namespace SafeVault.Tests.Tests;

[TestFixture]
public class TestSecurityDebugging
{
    private SafeVaultWebFactory _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new SafeVaultWebFactory();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task SecurityHeaders_ArePresentOnResponses()
    {
        var response = await _client.GetAsync("/webform.html");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Headers.Contains("Content-Security-Policy"), Is.True);
        Assert.That(response.Headers.Contains("X-Content-Type-Options"), Is.True);
        Assert.That(response.Headers.Contains("X-Frame-Options"), Is.True);
    }

    [Test]
    public async Task AdminSearch_BlocksSqlInjectionAndHandlesWildcardsSafely()
    {
        var adminLogin = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("safevault_admin", "AdminSafe!2026"));
        var adminAuth = (await adminLogin.Content.ReadFromJsonAsync<AuthResponse>())!;

        using var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.Token);

        var sqliSearch = await adminClient.GetAsync("/api/admin/users/search?query=" + Uri.EscapeDataString("admin' UNION SELECT 1,2,3,4,5--"));
        Assert.That(sqliSearch.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var validSearch = await adminClient.GetAsync("/api/admin/users/search?query=safevault");
        Assert.That(validSearch.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var users = await validSearch.Content.ReadFromJsonAsync<List<UserSummaryDto>>();
        Assert.That(users, Is.Not.Null);
        Assert.That(users!.Any(u => u.Username == "safevault_admin"), Is.True);
    }

    [Test]
    public async Task VaultCreate_RejectsXssAndEncodesHtmlCharacters()
    {
        var reg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("dave_xss", "dave@example.com", "DaveSafe!2026"));
        var auth = (await reg.Content.ReadFromJsonAsync<AuthResponse>())!;

        using var userClient = _factory.CreateClient();
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var xssAttempt = await userClient.PostAsJsonAsync("/api/vault",
            new CreateVaultItemRequest("<script>fetch('/steal')</script>", "contenido"));
        Assert.That(xssAttempt.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var angleBracketText = await userClient.PostAsJsonAsync("/api/vault",
            new CreateVaultItemRequest("Nota & clave <segura>", "Valor > 100 & \"protegido\""));
        Assert.That(angleBracketText.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var created = (await angleBracketText.Content.ReadFromJsonAsync<VaultItemDto>())!;
        Assert.That(created.Title, Does.Contain("&lt;segura&gt;"));
        Assert.That(created.SecretContent, Does.Contain("&amp;"));
    }
}
