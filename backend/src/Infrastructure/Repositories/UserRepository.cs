using System.Globalization;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Domain.Entities;
using EquipmentInventory.Infrastructure.Data;
using Microsoft.Data.Sqlite;

namespace EquipmentInventory.Infrastructure.Repositories;

public class UserRepository(IDbConnectionFactory connectionFactory) : IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Username, Email, PasswordHash, Role, CreatedAt
            FROM Users
            WHERE Email = $email;
            """;
        cmd.Parameters.AddWithValue("$email", email);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Username, Email, PasswordHash, Role, CreatedAt
            FROM Users
            WHERE Username = $username;
            """;
        cmd.Parameters.AddWithValue("$username", username);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<bool> CreateAsync(User user)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Users (Id, Username, Email, PasswordHash, Role, CreatedAt)
            VALUES ($id, $username, $email, $passwordHash, $role, $createdAt);
            """;
        cmd.Parameters.AddWithValue("$id", user.Id.ToString());
        cmd.Parameters.AddWithValue("$username", user.Username);
        cmd.Parameters.AddWithValue("$email", user.Email);
        cmd.Parameters.AddWithValue("$passwordHash", user.PasswordHash);
        cmd.Parameters.AddWithValue("$role", user.Role);
        cmd.Parameters.AddWithValue("$createdAt", user.CreatedAt.ToString("O"));

        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static User MapUser(SqliteDataReader reader) => new()
    {
        Id = Guid.Parse(reader.GetString(0)),
        Username = reader.GetString(1),
        Email = reader.GetString(2),
        PasswordHash = reader.GetString(3),
        Role = reader.GetString(4),
        CreatedAt = DateTime.Parse(reader.GetString(5), null, DateTimeStyles.RoundtripKind)
    };
}