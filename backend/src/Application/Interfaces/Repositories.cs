using EquipmentInventory.Domain.Entities;

namespace EquipmentInventory.Application.Interfaces;

public interface IEquipmentRepository
{
    Task<IEnumerable<Equipment>> GetAllAsync();
    Task<Equipment?> GetByIdAsync(Guid id);
    Task<Equipment?> GetByAssetTagAsync(string assetTag);
    Task<bool> CreateAsync(Equipment equipment);
    Task<bool> UpdateAsync(Equipment equipment);
    Task<bool> DeleteAsync(Guid id);
}

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByUsernameAsync(string username);
    Task<bool> CreateAsync(User user);
}
