using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Api.Controllers;

[ApiController, Route("api/v1/specialist-fire-service-types"), Authorize(Roles = AppRoles.Admin)]
public sealed class SpecialistFireServiceTypesController(AppDbContext db) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<IReadOnlyList<SpecialistServiceDto>>> GetAll() => Ok(await db.SpecialistFireServiceTypes.AsNoTracking().Select(x => new SpecialistServiceDto(x.SpecialistId, x.FireServiceTypeId)).ToListAsync());
    [HttpGet("{specialistId:int}/{fireServiceTypeId:int}")] public async Task<IActionResult> Get(int specialistId, int fireServiceTypeId) => await db.SpecialistFireServiceTypes.AsNoTracking().AnyAsync(x => x.SpecialistId == specialistId && x.FireServiceTypeId == fireServiceTypeId) ? Ok(new SpecialistServiceDto(specialistId, fireServiceTypeId)) : NotFound();
    [HttpPost] public async Task<IActionResult> Create(SpecialistServiceUpsertDto dto) { var x = new SpecialistFireServiceType { SpecialistId = dto.SpecialistId, FireServiceTypeId = dto.FireServiceTypeId }; db.SpecialistFireServiceTypes.Add(x); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { specialistId = x.SpecialistId, fireServiceTypeId = x.FireServiceTypeId }, new SpecialistServiceDto(x.SpecialistId, x.FireServiceTypeId)); }
    [HttpPut("{specialistId:int}/{fireServiceTypeId:int}")] public async Task<IActionResult> Update(int specialistId, int fireServiceTypeId, SpecialistServiceUpsertDto dto) { var x = await db.SpecialistFireServiceTypes.FindAsync(specialistId, fireServiceTypeId); if (x is null) return NotFound(); db.SpecialistFireServiceTypes.Remove(x); db.SpecialistFireServiceTypes.Add(new SpecialistFireServiceType { SpecialistId = dto.SpecialistId, FireServiceTypeId = dto.FireServiceTypeId }); await db.SaveChangesAsync(); return NoContent(); }
    [HttpDelete("{specialistId:int}/{fireServiceTypeId:int}")] public async Task<IActionResult> Delete(int specialistId, int fireServiceTypeId) { var x = await db.SpecialistFireServiceTypes.FindAsync(specialistId, fireServiceTypeId); if (x is null) return NotFound(); db.Remove(x); await db.SaveChangesAsync(); return NoContent(); }
}
