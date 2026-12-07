using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentInventory.Auth.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatusController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("public")]
    public IActionResult GetPublicStatus() =>
        Ok(new
        {
            service = "Auth.Api",
            access = "Public (Non-Authorized)",
            message = "This endpoint is accessible without authentication.",
            timestamp = DateTime.UtcNow
        });

    [Authorize]
    [HttpGet("protected")]
    public IActionResult GetProtectedStatus() =>
        Ok(new
        {
            service = "Auth.Api",
            access = "Protected (Authorized)",
            username = User.Identity?.Name ?? "Unknown",
            email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email"),
            role = User.FindFirstValue(ClaimTypes.Role),
            timestamp = DateTime.UtcNow
        });
}