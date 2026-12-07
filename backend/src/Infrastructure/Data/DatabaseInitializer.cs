using EquipmentInventory.Application.Interfaces;

namespace EquipmentInventory.Infrastructure.Data;

public class DatabaseInitializer(IDbConnectionFactory connectionFactory, IPasswordHasher passwordHasher)
{
    public async Task InitializeAsync(bool seedDemoData = true)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        var createTablesSql = """
            CREATE TABLE IF NOT EXISTS Users (
                Id TEXT PRIMARY KEY,
                Username TEXT NOT NULL UNIQUE,
                Email TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'User',
                CreatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Equipment (
                Id TEXT PRIMARY KEY,
                AssetTag TEXT NOT NULL UNIQUE,
                Name TEXT NOT NULL,
                Category TEXT NOT NULL,
                Status TEXT NOT NULL,
                AssignedTo TEXT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );
            """;

        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = createTablesSql;
            await cmd.ExecuteNonQueryAsync();
        }

        if (!seedDemoData) return;

        await SeedUsersAsync(connection);
        await SeedEquipmentAsync(connection);
    }

    private async Task SeedUsersAsync(Microsoft.Data.Sqlite.SqliteConnection connection)
    {
        await using var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = "SELECT COUNT(1) FROM Users;";
        var count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());
        if (count > 0) return;

        await using var insertCmd = connection.CreateCommand();
        insertCmd.CommandText = """
            INSERT INTO Users (Id, Username, Email, PasswordHash, Role, CreatedAt)
            VALUES ($id, $username, $email, $passwordHash, $role, $createdAt);
            """;
        insertCmd.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        insertCmd.Parameters.AddWithValue("$username", "admin");
        insertCmd.Parameters.AddWithValue("$email", "admin@demo.com");
        insertCmd.Parameters.AddWithValue("$passwordHash", passwordHasher.Hash("Demo123!"));
        insertCmd.Parameters.AddWithValue("$role", "Admin");
        insertCmd.Parameters.AddWithValue("$createdAt", DateTime.UtcNow.ToString("O"));
        await insertCmd.ExecuteNonQueryAsync();
    }

    private static async Task SeedEquipmentAsync(Microsoft.Data.Sqlite.SqliteConnection connection)
    {
        await using var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = "SELECT COUNT(1) FROM Equipment;";
        var count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync());
        if (count > 0) return;

        var now = DateTime.UtcNow.ToString("O");
        var items = new (string Tag, string Name, string Category, string Status, string? AssignedTo)[]
        {
            ("LT-1001", "MacBook Pro 14 M3", "Laptop", "Assigned", "Elena Rostova"),
            ("LT-1002", "Lenovo ThinkPad X1 Carbon", "Laptop", "Available", null),
            ("MN-2001", "Dell UltraSharp 27 4K", "Monitor", "Assigned", "Marcus Vance"),
            ("DK-3001", "CalDigit TS4 Thunderbolt Dock", "Accessory", "Maintenance", null)
        };

        foreach (var item in items)
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                INSERT INTO Equipment (Id, AssetTag, Name, Category, Status, AssignedTo, CreatedAt, UpdatedAt)
                VALUES ($id, $assetTag, $name, $category, $status, $assignedTo, $createdAt, $updatedAt);
                """;
            cmd.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("$assetTag", item.Tag);
            cmd.Parameters.AddWithValue("$name", item.Name);
            cmd.Parameters.AddWithValue("$category", item.Category);
            cmd.Parameters.AddWithValue("$status", item.Status);
            cmd.Parameters.AddWithValue("$assignedTo", (object?)item.AssignedTo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$createdAt", now);
            cmd.Parameters.AddWithValue("$updatedAt", now);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}