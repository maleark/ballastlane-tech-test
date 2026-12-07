using EquipmentInventory.Application.DTOs;
using EquipmentInventory.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentInventory.Inventory.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class EquipmentController(IEquipmentService equipmentService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EquipmentResponse>>> GetAll()
    {
        var items = await equipmentService.GetAllAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EquipmentResponse>> GetById(Guid id)
    {
        var item = await equipmentService.GetByIdAsync(id);
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<EquipmentResponse>> Create([FromBody] CreateEquipmentRequest request)
    {
        var created = await equipmentService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EquipmentResponse>> Update(Guid id, [FromBody] UpdateEquipmentRequest request)
    {
        var updated = await equipmentService.UpdateAsync(id, request);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await equipmentService.DeleteAsync(id);
        return NoContent();
    }
}