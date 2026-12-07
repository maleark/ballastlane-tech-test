using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Auth.Api.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace EquipmentInventory.UnitTests.Api;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock = new();
    private readonly AuthController _sut;

    public AuthControllerTests()
    {
        _sut = new AuthController(_authServiceMock.Object);
    }

    [Fact]
    public async Task Register_ShouldReturn201Created_WithAuthResponse()
    {
        var request = new RegisterRequest("martin", "martin@demo.com", "Demo123!");
        var expected = new AuthResponse("jwt-token", "martin", "martin@demo.com", "User");
        _authServiceMock.Setup(s => s.RegisterAsync(request)).ReturnsAsync(expected);

        var actionResult = await _sut.Register(request);

        var objectResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status201Created, objectResult.StatusCode);
        Assert.Equal(expected, objectResult.Value);
    }

    [Fact]
    public async Task Login_ShouldReturn200Ok_WithAuthResponse()
    {
        var request = new LoginRequest("admin@demo.com", "Demo123!");
        var expected = new AuthResponse("jwt-token", "admin", "admin@demo.com", "Admin");
        _authServiceMock.Setup(s => s.LoginAsync(request)).ReturnsAsync(expected);

        var actionResult = await _sut.Login(request);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(expected, okResult.Value);
    }

    [Fact]
    public void StatusController_PublicEndpoint_ShouldReturn200Ok()
    {
        var controller = new StatusController();

        var result = controller.GetPublicStatus();

        Assert.IsType<OkObjectResult>(result);
    }
}