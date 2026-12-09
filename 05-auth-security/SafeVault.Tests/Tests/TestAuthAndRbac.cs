using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeVault.API.Models;
using SafeVault.API.Services;
using SafeVault.Tests.Helpers;

namespace SafeVault.Tests.Tests;

[TestFixture]
public class TestAuthAndRbac
{
    private SafeVaultWebFactory _factory = null!;
    private HttpClient _client = null!;
    private PasswordService _passwordService = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new SafeVaultWebFactory();
        _client = _factory.CreateClient();
        _passwordService = new PasswordService();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public void PasswordHashing_UsesBCryptWithUniqueSalts()
    {
        const string plain = "MySecurePass!2026";
        var hash1 = _passwordService.HashPassword(plain);
        var hash2 = _passwordService.HashPassword(plain);

        Assert.That(hash1, Is.Not.EqualTo(plain));
        Assert.That(hash1, Does.StartWith("$2"));
        Assert.That(hash1, Is.Not.EqualTo(hash2));
        Assert.That(_passwordService.VerifyPassword(plain, hash1), Is.True);
        Assert.That(_passwordService.VerifyPassword("WrongPass!2026", hash1), Is.False);
    }

    [Test]
    public async Task Login_WithInvalidCredentialsOrSqlInjection_ReturnsUnauthorized()
    {
        var badPasswordResponse = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("safevault_admin", "WrongPassword!1"));
        Assert.That(badPasswordResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        var sqliLoginResponse = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("safevault_admin' OR '1'='1", "anything"));
        Assert.That(sqliLoginResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Rbac_EnforcesAuthenticationAndRolePermissions()
    {
        // 1. Acceso sin token -> 401 Unauthorized
        var anonVault = await _client.GetAsync("/api/vault");
        Assert.That(anonVault.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        var anonAdmin = await _client.GetAsync("/api/admin/dashboard");
        Assert.That(anonAdmin.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        // 2. Registrar usuario estándar (siempre recibe rol 'user')
        var registerRes = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("bob_user", "bob@example.com", "BobSecure!2026"));
        Assert.That(registerRes.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var bobAuth = await registerRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.That(bobAuth, Is.Not.Null);
        Assert.That(bobAuth!.Role, Is.EqualTo(Roles.User));

        // 3. Usuario con rol 'user' puede acceder a /api/vault, pero NO a /api/admin/dashboard -> 403 Forbidden
        using var userClient = _factory.CreateClient();
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobAuth.Token);

        var userVaultRes = await userClient.GetAsync("/api/vault");
        Assert.That(userVaultRes.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var userAdminRes = await userClient.GetAsync("/api/admin/dashboard");
        Assert.That(userAdminRes.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        // 4. Usuario con rol 'admin' sí puede acceder al panel de administración -> 200 OK
        var adminLoginRes = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("safevault_admin", "AdminSafe!2026"));
        Assert.That(adminLoginRes.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var adminAuth = await adminLoginRes.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.That(adminAuth, Is.Not.Null);
        Assert.That(adminAuth!.Role, Is.EqualTo(Roles.Admin));

        using var adminClient = _factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.Token);

        var adminDashboardRes = await adminClient.GetAsync("/api/admin/dashboard");
        Assert.That(adminDashboardRes.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var adminUsersRes = await adminClient.GetAsync("/api/admin/users");
        Assert.That(adminUsersRes.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Vault_PreventsIdorBetweenUsers()
    {
        var aliceReg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("alice_idor", "alice.idor@example.com", "AliceSafe!2026"));
        Assert.That(aliceReg.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var aliceAuth = (await aliceReg.Content.ReadFromJsonAsync<AuthResponse>())!;

        var carolReg = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("carol_idor", "carol.idor@example.com", "CarolSafe!2026"));
        Assert.That(carolReg.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var carolAuth = (await carolReg.Content.ReadFromJsonAsync<AuthResponse>())!;

        using var aliceClient = _factory.CreateClient();
        aliceClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", aliceAuth.Token);

        var createRes = await aliceClient.PostAsJsonAsync("/api/vault",
            new CreateVaultItemRequest("Clave Maestra", "Secreto-privado-de-Alice"));
        Assert.That(createRes.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var createdItem = (await createRes.Content.ReadFromJsonAsync<VaultItemDto>())!;

        using var carolClient = _factory.CreateClient();
        carolClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", carolAuth.Token);

        var deleteAttempt = await carolClient.DeleteAsync($"/api/vault/{createdItem.ItemId}");
        Assert.That(deleteAttempt.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }
}
