using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Api.Controllers;

[ApiController, Route("api/v1/safety-requests"), Authorize(Roles = AppRoles.Admin)]
public sealed class SafetyRequestsController(AppDbContext db) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<IReadOnlyList<SafetyRequestDto>>> GetAll() => Ok((await db.SafetyRequests.AsNoTracking().OrderBy(x => x.SafetyRequestId).ToListAsync()).Select(ToDto));
    [HttpGet("{id:int}")] public async Task<IActionResult> Get(int id) { var x = await db.SafetyRequests.FindAsync(id); return x is null ? NotFound() : Ok(ToDto(x)); }
    [HttpPost] public async Task<IActionResult> Create(SafetyRequestUpsertDto dto) { var x = FromDto(dto); db.Add(x); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = x.SafetyRequestId }, ToDto(x)); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id, SafetyRequestUpsertDto dto) { var x = await db.SafetyRequests.FindAsync(id); if (x is null) return NotFound(); x.ClientId = dto.ClientId; x.FireServiceTypeId = dto.FireServiceTypeId; x.Title = dto.Title.Trim(); x.Description = dto.Description.Trim(); x.ExactAddress = dto.ExactAddress.Trim(); x.Status = Enum.Parse<SafetyRequestStatus>(dto.Status); await db.SaveChangesAsync(); return NoContent(); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) { var x = await db.SafetyRequests.FindAsync(id); if (x is null) return NotFound(); db.Remove(x); await db.SaveChangesAsync(); return NoContent(); }
    private static SafetyRequest FromDto(SafetyRequestUpsertDto d) => new() { ClientId = d.ClientId, FireServiceTypeId = d.FireServiceTypeId, Title = d.Title.Trim(), Description = d.Description.Trim(), ExactAddress = d.ExactAddress.Trim(), Status = Enum.Parse<SafetyRequestStatus>(d.Status) };
    private static SafetyRequestDto ToDto(SafetyRequest x) => new(x.SafetyRequestId, x.ClientId, x.FireServiceTypeId, x.Title, x.Description, x.ExactAddress, x.Status.ToString(), x.CreatedAt);
}
