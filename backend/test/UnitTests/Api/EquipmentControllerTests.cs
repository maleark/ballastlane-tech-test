using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Application.Interfaces;
using EquipmentInventory.Inventory.Api.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace EquipmentInventory.UnitTests.Api;

public class EquipmentControllerTests
{
    private readonly Mock<IEquipmentService> _serviceMock = new();
    private readonly EquipmentController _sut;

    public EquipmentControllerTests()
    {
        _sut = new EquipmentController(_serviceMock.Object);
    }

    [Fact]
    public async Task GetAll_ShouldReturn200Ok_WithItems()
    {
        var items = new List<EquipmentResponse>
        {
            new(Guid.NewGuid(), "LT-1001", "MacBook Pro", "Laptop", "Available", null, DateTime.UtcNow, DateTime.UtcNow)
        };
        _serviceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(items);

        var result = await _sut.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var returned = Assert.IsAssignableFrom<IEnumerable<EquipmentResponse>>(ok.Value);
        Assert.Single(returned);
    }

    [Fact]
    public async Task Create_ShouldReturn201CreatedAtAction_WithCreatedItem()
    {
        var id = Guid.NewGuid();
        var request = new CreateEquipmentRequest("LT-2001", "ThinkPad", "Laptop", "Available", null);
        var created = new EquipmentResponse(id, "LT-2001", "ThinkPad", "Laptop", "Available", null, DateTime.UtcNow, DateTime.UtcNow);
        _serviceMock.Setup(s => s.CreateAsync(request)).ReturnsAsync(created);

        var result = await _sut.Create(request);

        var createdAt = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(EquipmentController.GetById), createdAt.ActionName);
        Assert.Equal(created, createdAt.Value);
    }

    [Fact]
    public async Task Update_ShouldReturn200Ok_WithUpdatedItem()
    {
        var id = Guid.NewGuid();
        var request = new UpdateEquipmentRequest("LT-2001", "ThinkPad X1", "Laptop", "Assigned", "Ana");
        var updated = new EquipmentResponse(id, "LT-2001", "ThinkPad X1", "Laptop", "Assigned", "Ana", DateTime.UtcNow, DateTime.UtcNow);
        _serviceMock.Setup(s => s.UpdateAsync(id, request)).ReturnsAsync(updated);

        var result = await _sut.Update(id, request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(updated, ok.Value);
    }

    [Fact]
    public async Task Delete_ShouldReturn204NoContent()
    {
        var id = Guid.NewGuid();
        _serviceMock.Setup(s => s.DeleteAsync(id)).Returns(Task.CompletedTask);

        var result = await _sut.Delete(id);

        Assert.IsType<NoContentResult>(result);
    }
}