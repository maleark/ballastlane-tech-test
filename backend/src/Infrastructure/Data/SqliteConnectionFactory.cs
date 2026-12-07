using Microsoft.Data.Sqlite;

namespace EquipmentInventory.Infrastructure.Data;

public interface IDbConnectionFactory
{
    SqliteConnection CreateConnection();
}

public class SqliteConnectionFactory(string connectionString) : IDbConnectionFactory
{
    public SqliteConnection CreateConnection() => new(connectionString);
}
