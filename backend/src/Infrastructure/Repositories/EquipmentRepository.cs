using System.Globalization;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Domain.Entities;
using EquipmentInventory.Infrastructure.Data;
using Microsoft.Data.Sqlite;

namespace EquipmentInventory.Infrastructure.Repositories;

public class EquipmentRepository(IDbConnectionFactory connectionFactory) : IEquipmentRepository
{
    public async Task<IEnumerable<Equipment>> GetAllAsync()
    {
        var list = new List<Equipment>();
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Id, AssetTag, Name, Category, Status, AssignedTo, CreatedAt, UpdatedAt
            FROM Equipment
            ORDER BY CreatedAt DESC;
            """;

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapEquipment(reader));
        }

        return list;
    }

    public async Task<Equipment?> GetByIdAsync(Guid id)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Id, AssetTag, Name, Category, Status, AssignedTo, CreatedAt, UpdatedAt
            FROM Equipment
            WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id.ToString());

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapEquipment(reader) : null;
    }

    public async Task<Equipment?> GetByAssetTagAsync(string assetTag)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Id, AssetTag, Name, Category, Status, AssignedTo, CreatedAt, UpdatedAt
            FROM Equipment
            WHERE AssetTag = $assetTag;
            """;
        cmd.Parameters.AddWithValue("$assetTag", assetTag);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapEquipment(reader) : null;
    }

    public async Task<bool> CreateAsync(Equipment equipment)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Equipment (Id, AssetTag, Name, Category, Status, AssignedTo, CreatedAt, UpdatedAt)
            VALUES ($id, $assetTag, $name, $category, $status, $assignedTo, $createdAt, $updatedAt);
            """;
        cmd.Parameters.AddWithValue("$id", equipment.Id.ToString());
        cmd.Parameters.AddWithValue("$assetTag", equipment.AssetTag);
        cmd.Parameters.AddWithValue("$name", equipment.Name);
        cmd.Parameters.AddWithValue("$category", equipment.Category);
        cmd.Parameters.AddWithValue("$status", equipment.Status.ToString());
        cmd.Parameters.AddWithValue("$assignedTo", (object?)equipment.AssignedTo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$createdAt", equipment.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$updatedAt", equipment.UpdatedAt.ToString("O"));

        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> UpdateAsync(Equipment equipment)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            UPDATE Equipment
            SET AssetTag = $assetTag,
                Name = $name,
                Category = $category,
                Status = $status,
                AssignedTo = $assignedTo,
                UpdatedAt = $updatedAt
            WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", equipment.Id.ToString());
        cmd.Parameters.AddWithValue("$assetTag", equipment.AssetTag);
        cmd.Parameters.AddWithValue("$name", equipment.Name);
        cmd.Parameters.AddWithValue("$category", equipment.Category);
        cmd.Parameters.AddWithValue("$status", equipment.Status.ToString());
        cmd.Parameters.AddWithValue("$assignedTo", (object?)equipment.AssignedTo ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$updatedAt", equipment.UpdatedAt.ToString("O"));

        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await using var connection = connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Equipment WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id.ToString());

        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private static Equipment MapEquipment(SqliteDataReader reader) => new()
    {
        Id = Guid.Parse(reader.GetString(0)),
        AssetTag = reader.GetString(1),
        Name = reader.GetString(2),
        Category = reader.GetString(3),
        Status = Enum.Parse<EquipmentStatus>(reader.GetString(4)),
        AssignedTo = reader.IsDBNull(5) ? null : reader.GetString(5),
        CreatedAt = DateTime.Parse(reader.GetString(6), null, DateTimeStyles.RoundtripKind),
        UpdatedAt = DateTime.Parse(reader.GetString(7), null, DateTimeStyles.RoundtripKind)
    };
}