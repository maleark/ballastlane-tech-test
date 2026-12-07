using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Domain.Entities;

namespace EquipmentInventory.Application.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface ITokenGenerator
{
    string GenerateToken(User user);
}

public interface IEquipmentService
{
    Task<IEnumerable<EquipmentResponse>> GetAllAsync();
    Task<EquipmentResponse> GetByIdAsync(Guid id);
    Task<EquipmentResponse> CreateAsync(CreateEquipmentRequest request);
    Task<EquipmentResponse> UpdateAsync(Guid id, UpdateEquipmentRequest request);
    Task DeleteAsync(Guid id);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}