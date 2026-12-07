using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Application.Exceptions;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Domain.Entities;

namespace EquipmentInventory.Application.Services;

public class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITokenGenerator tokenGenerator) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length < 3)
            throw new ValidationException("Username must be at least 3 characters long.");
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new ValidationException("A valid email address is required.");
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            throw new ValidationException("Password must be at least 6 characters long.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUsername = request.Username.Trim();

        if (await userRepository.GetByEmailAsync(normalizedEmail) is not null)
            throw new ConflictException("Email is already registered.");
        if (await userRepository.GetByUsernameAsync(normalizedUsername) is not null)
            throw new ConflictException("Username is already taken.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = normalizedUsername,
            Email = normalizedEmail,
            PasswordHash = passwordHasher.Hash(request.Password),
            Role = "User",
            CreatedAt = DateTime.UtcNow
        };

        await userRepository.CreateAsync(user);
        var token = tokenGenerator.GenerateToken(user);

        return new AuthResponse(token, user.Username, user.Email, user.Role);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new UnauthorizedException("Invalid email or password.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByEmailAsync(normalizedEmail);

        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        var token = tokenGenerator.GenerateToken(user);
        return new AuthResponse(token, user.Username, user.Email, user.Role);
    }
}