using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Application.Exceptions;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Application.Services;
using EquipmentInventory.Domain.Entities;
using Moq;

namespace EquipmentInventory.UnitTests.Application;

public class EquipmentServiceTests
{
    private readonly Mock<IEquipmentRepository> _repoMock = new();
    private readonly EquipmentService _sut;

    public EquipmentServiceTests()
    {
        _sut = new EquipmentService(_repoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowConflict_WhenAssetTagAlreadyExists()
    {
        var request = new CreateEquipmentRequest("lt-001", "MacBook Pro", "Laptop", "Available", null);
        _repoMock.Setup(r => r.GetByAssetTagAsync("LT-001"))
                 .ReturnsAsync(new Equipment { Id = Guid.NewGuid(), AssetTag = "LT-001" });

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowValidation_WhenStatusIsAssignedWithoutAssignee()
    {
        var request = new CreateEquipmentRequest("LT-002", "ThinkPad X1", "Laptop", "Assigned", "   ");

        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_ShouldClearAssignedTo_WhenStatusIsAvailable()
    {
        var request = new CreateEquipmentRequest("lt-003", "Dell XPS 15", "Laptop", "Available", "Someone");
        _repoMock.Setup(r => r.GetByAssetTagAsync("LT-003")).ReturnsAsync((Equipment?)null);
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Equipment>())).ReturnsAsync(true);

        var result = await _sut.CreateAsync(request);

        Assert.Equal("LT-003", result.AssetTag);
        Assert.Equal("Available", result.Status);
        Assert.Null(result.AssignedTo);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Equipment>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrowNotFound_WhenItemDoesNotExist()
    {
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Equipment?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteAsync_ShouldThrowNotFound_WhenDeleteReturnsFalse()
    {
        _repoMock.Setup(r => r.DeleteAsync(It.IsAny<Guid>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeleteAsync(Guid.NewGuid()));
    }
}