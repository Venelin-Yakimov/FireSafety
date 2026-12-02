using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FireSafety.Api.Controllers;

/// <summary>Административно управление на потребителите.</summary>
[ApiController, Route("api/v1/admin"), Authorize(Roles = AppRoles.Admin)]
public sealed class AdminController(AdminService service) : ControllerBase
{
    [HttpGet("users")]
    [ProducesResponseType<IReadOnlyList<AdminUserDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers([FromQuery] string? role, [FromQuery] bool? blocked) =>
        Ok(await service.GetUsersAsync(role, blocked));

    [HttpPost("users/{id:int}/block")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Block(int id)
    {
        await service.SetBlockedAsync(User.GetUserId(), id, isBlocked: true);
        return NoContent();
    }

    [HttpPost("users/{id:int}/unblock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unblock(int id)
    {
        await service.SetBlockedAsync(User.GetUserId(), id, isBlocked: false);
        return NoContent();
    }
}
