using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Application.Exceptions;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Application.Services;
using EquipmentInventory.Domain.Entities;
using Moq;

namespace EquipmentInventory.UnitTests.Application;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IPasswordHasher> _hasherMock = new();
    private readonly Mock<ITokenGenerator> _tokenMock = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(_userRepoMock.Object, _hasherMock.Object, _tokenMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_ShouldThrowConflict_WhenEmailAlreadyExists()
    {
        var request = new RegisterRequest("martin", "Admin@Demo.com", "Secure123!");
        _userRepoMock.Setup(r => r.GetByEmailAsync("admin@demo.com"))
                     .ReturnsAsync(new User { Id = Guid.NewGuid(), Email = "admin@demo.com" });

        await Assert.ThrowsAsync<ConflictException>(() => _sut.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_ShouldHashPasswordAndReturnToken_WhenValid()
    {
        var request = new RegisterRequest("martin", "Martin@Demo.com", "Secure123!");
        _userRepoMock.Setup(r => r.GetByEmailAsync("martin@demo.com")).ReturnsAsync((User?)null);
        _userRepoMock.Setup(r => r.GetByUsernameAsync("martin")).ReturnsAsync((User?)null);
        _hasherMock.Setup(h => h.Hash("Secure123!")).Returns("hashed_pw");
        _userRepoMock.Setup(r => r.CreateAsync(It.IsAny<User>())).ReturnsAsync(true);
        _tokenMock.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns("fake-jwt-token");

        var result = await _sut.RegisterAsync(request);

        Assert.Equal("fake-jwt-token", result.Token);
        Assert.Equal("martin@demo.com", result.Email);
        _userRepoMock.Verify(r => r.CreateAsync(It.Is<User>(u => u.PasswordHash == "hashed_pw")), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorized_WhenPasswordIsInvalid()
    {
        var user = new User { Email = "admin@demo.com", PasswordHash = "hashed_pw" };
        _userRepoMock.Setup(r => r.GetByEmailAsync("admin@demo.com")).ReturnsAsync(user);
        _hasherMock.Setup(h => h.Verify("wrong", "hashed_pw")).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest("admin@demo.com", "wrong")));
    }
}