using Microsoft.Data.Sqlite;
using SafeVault.API.Models;

namespace SafeVault.API.Data;

public interface ISafeVaultRepository
{
    Task InitializeDatabaseAsync();
    Task<int> CreateUserAsync(string username, string email, string passwordHash, string role = Roles.User);
    Task<User?> GetUserByUsernameAsync(string username);
    Task<User?> GetUserByEmailAsync(string email);
    Task<User?> GetUserByIdAsync(int userId);
    Task<IReadOnlyList<UserSummaryDto>> GetAllUsersAsync();
    Task<IReadOnlyList<UserSummaryDto>> SearchUsersByUsernameAsync(string searchTerm);
    Task<bool> UpdateUserRoleAsync(int userId, string newRole);
    Task<int> CreateVaultItemAsync(int userId, string title, string secretContent);
    Task<IReadOnlyList<VaultItemDto>> GetVaultItemsByUserAsync(int userId);
    Task<VaultItem?> GetVaultItemByIdAsync(int itemId);
    Task<bool> DeleteVaultItemAsync(int itemId, int userId);
}

/// <summary>
/// Repositorio SQLite que utiliza exclusivamente consultas SQL parametrizadas para prevenir inyección de SQL.
/// </summary>
public class SafeVaultRepository : ISafeVaultRepository
{
    private readonly string _connectionString;

    public SafeVaultRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SafeVaultDb")
            ?? "Data Source=safevault.db";
    }

    public SafeVaultRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        await pragma.ExecuteNonQueryAsync();
        return connection;
    }

    public async Task InitializeDatabaseAsync()
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Users (
                UserID INTEGER PRIMARY KEY AUTOINCREMENT,
                Username VARCHAR(100) NOT NULL UNIQUE,
                Email VARCHAR(100) NOT NULL UNIQUE,
                PasswordHash VARCHAR(255) NOT NULL DEFAULT '',
                Role VARCHAR(20) NOT NULL DEFAULT 'user',
                CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS VaultItems (
                ItemID INTEGER PRIMARY KEY AUTOINCREMENT,
                UserID INTEGER NOT NULL,
                Title VARCHAR(120) NOT NULL,
                SecretContent TEXT NOT NULL,
                CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
            );
            """;
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> CreateUserAsync(string username, string email, string passwordHash, string role = Roles.User)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Users (Username, Email, PasswordHash, Role)
            VALUES (@username, @email, @passwordHash, @role);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@username", username);
        cmd.Parameters.AddWithValue("@email", email);
        cmd.Parameters.AddWithValue("@passwordHash", passwordHash);
        cmd.Parameters.AddWithValue("@role", role.ToLowerInvariant());

        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        return await GetUserByFieldAsync("Username", username);
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await GetUserByFieldAsync("Email", email);
    }

    public async Task<User?> GetUserByIdAsync(int userId)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT UserID, Username, Email, PasswordHash, Role, CreatedAt
            FROM Users
            WHERE UserID = @userId
            LIMIT 1;
            """;
        cmd.Parameters.AddWithValue("@userId", userId);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    private async Task<User?> GetUserByFieldAsync(string columnName, string value)
    {
        // Lista blanca explícita de columnas permitidas antes de construir la consulta parametrizada.
        var filterClause = columnName switch
        {
            "Username" => "LOWER(Username) = LOWER(@value)",
            "Email" => "LOWER(Email) = LOWER(@value)",
            _ => throw new ArgumentOutOfRangeException(nameof(columnName))
        };

        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
            SELECT UserID, Username, Email, PasswordHash, Role, CreatedAt
            FROM Users
            WHERE {filterClause}
            LIMIT 1;
            """;
        cmd.Parameters.AddWithValue("@value", value);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetAllUsersAsync()
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT UserID, Username, Email, Role, CreatedAt
            FROM Users
            ORDER BY UserID ASC;
            """;

        return await ReadUserSummariesAsync(cmd);
    }

    public async Task<IReadOnlyList<UserSummaryDto>> SearchUsersByUsernameAsync(string searchTerm)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();

        var escaped = searchTerm
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_");

        cmd.CommandText = """
            SELECT UserID, Username, Email, Role, CreatedAt
            FROM Users
            WHERE Username LIKE @pattern ESCAPE '\'
            ORDER BY Username ASC;
            """;
        cmd.Parameters.AddWithValue("@pattern", $"%{escaped}%");

        return await ReadUserSummariesAsync(cmd);
    }

    public async Task<bool> UpdateUserRoleAsync(int userId, string newRole)
    {
        if (!Roles.ValidRoles.Contains(newRole))
        {
            return false;
        }

        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            UPDATE Users
            SET Role = @role
            WHERE UserID = @userId;
            """;
        cmd.Parameters.AddWithValue("@role", newRole.ToLowerInvariant());
        cmd.Parameters.AddWithValue("@userId", userId);

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<int> CreateVaultItemAsync(int userId, string title, string secretContent)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO VaultItems (UserID, Title, SecretContent)
            VALUES (@userId, @title, @secretContent);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@userId", userId);
        cmd.Parameters.AddWithValue("@title", title);
        cmd.Parameters.AddWithValue("@secretContent", secretContent);

        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task<IReadOnlyList<VaultItemDto>> GetVaultItemsByUserAsync(int userId)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT ItemID, Title, SecretContent, CreatedAt
            FROM VaultItems
            WHERE UserID = @userId
            ORDER BY ItemID DESC;
            """;
        cmd.Parameters.AddWithValue("@userId", userId);

        var items = new List<VaultItemDto>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new VaultItemDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDateTime(3)));
        }
        return items;
    }

    public async Task<VaultItem?> GetVaultItemByIdAsync(int itemId)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT ItemID, UserID, Title, SecretContent, CreatedAt
            FROM VaultItems
            WHERE ItemID = @itemId
            LIMIT 1;
            """;
        cmd.Parameters.AddWithValue("@itemId", itemId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new VaultItem
        {
            ItemId = reader.GetInt32(0),
            UserId = reader.GetInt32(1),
            Title = reader.GetString(2),
            SecretContent = reader.GetString(3),
            CreatedAt = reader.GetDateTime(4)
        };
    }

    public async Task<bool> DeleteVaultItemAsync(int itemId, int userId)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            DELETE FROM VaultItems
            WHERE ItemID = @itemId AND UserID = @userId;
            """;
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@userId", userId);

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    private static async Task<IReadOnlyList<UserSummaryDto>> ReadUserSummariesAsync(SqliteCommand cmd)
    {
        var users = new List<UserSummaryDto>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            users.Add(new UserSummaryDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDateTime(4)));
        }
        return users;
    }

    private static User MapUser(SqliteDataReader reader)
    {
        return new User
        {
            UserId = reader.GetInt32(0),
            Username = reader.GetString(1),
            Email = reader.GetString(2),
            PasswordHash = reader.GetString(3),
            Role = reader.GetString(4),
            CreatedAt = reader.GetDateTime(5)
        };
    }
}
