using EquipmentInventory.Domain.Entities;
using EquipmentInventory.Infrastructure.Data;
using EquipmentInventory.Infrastructure.Repositories;
using EquipmentInventory.Infrastructure.Security;
using Microsoft.Data.Sqlite;

namespace EquipmentInventory.UnitTests.Infrastructure;

public class RepositoryTests : IDisposable
{
    private readonly SqliteConnection _anchorConnection;
    private readonly IDbConnectionFactory _factory;

    public RepositoryTests()
    {
        var dbName = $"TestDb_{Guid.NewGuid():N}";
        var connectionString = $"Data Source={dbName};Mode=Memory;Cache=Shared";

        _anchorConnection = new SqliteConnection(connectionString);
        _anchorConnection.Open();

        _factory = new SqliteConnectionFactory(connectionString);
        var initializer = new DatabaseInitializer(_factory, new BcryptPasswordHasher());
        initializer.InitializeAsync(seedDemoData: false).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task EquipmentRepository_ShouldPerformFullCrud()
    {
        var repo = new EquipmentRepository(_factory);
        var item = new Equipment
        {
            Id = Guid.NewGuid(),
            AssetTag = "LT-9999",
            Name = "Surface Laptop",
            Category = "Laptop",
            Status = EquipmentStatus.Available,
            AssignedTo = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        Assert.True(await repo.CreateAsync(item));

        var fetched = await repo.GetByIdAsync(item.Id);
        Assert.NotNull(fetched);
        Assert.Equal("LT-9999", fetched.AssetTag);

        fetched.Status = EquipmentStatus.Assigned;
        fetched.AssignedTo = "Martin";
        fetched.UpdatedAt = DateTime.UtcNow;
        Assert.True(await repo.UpdateAsync(fetched));

        var updated = await repo.GetByAssetTagAsync("LT-9999");
        Assert.Equal("Martin", updated?.AssignedTo);

        Assert.True(await repo.DeleteAsync(item.Id));
        Assert.Null(await repo.GetByIdAsync(item.Id));
    }

    [Fact]
    public async Task UserRepository_ShouldCreateAndFindUserByEmailAndUsername()
    {
        var repo = new UserRepository(_factory);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "tester",
            Email = "tester@demo.com",
            PasswordHash = "hashed",
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        Assert.True(await repo.CreateAsync(user));

        var byEmail = await repo.GetByEmailAsync("tester@demo.com");
        var byUsername = await repo.GetByUsernameAsync("tester");

        Assert.NotNull(byEmail);
        Assert.NotNull(byUsername);
        Assert.Equal(user.Id, byEmail.Id);
    }

    public void Dispose()
    {
        _anchorConnection.Dispose();
    }
}