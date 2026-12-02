using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Api.Controllers;

[ApiController, Route("api/v1/offers"), Authorize(Roles = AppRoles.Admin)]
public sealed class OffersController(AppDbContext db) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<IReadOnlyList<OfferDto>>> GetAll() => Ok((await db.Offers.AsNoTracking().OrderBy(x => x.OfferId).ToListAsync()).Select(ToDto));
    [HttpGet("{id:int}")] public async Task<IActionResult> Get(int id) { var x = await db.Offers.FindAsync(id); return x is null ? NotFound() : Ok(ToDto(x)); }
    [HttpPost] public async Task<IActionResult> Create(OfferUpsertDto dto) { var x = FromDto(dto); db.Add(x); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = x.OfferId }, ToDto(x)); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id, OfferUpsertDto dto) { var x = await db.Offers.FindAsync(id); if (x is null) return NotFound(); x.SafetyRequestId = dto.SafetyRequestId; x.FireSpecialistId = dto.FireSpecialistId; x.Price = dto.Price; x.Message = dto.Message?.Trim(); x.Status = Enum.Parse<OfferStatus>(dto.Status); await db.SaveChangesAsync(); return NoContent(); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) { var x = await db.Offers.FindAsync(id); if (x is null) return NotFound(); db.Remove(x); await db.SaveChangesAsync(); return NoContent(); }
    private static Offer FromDto(OfferUpsertDto d) => new() { SafetyRequestId = d.SafetyRequestId, FireSpecialistId = d.FireSpecialistId, Price = d.Price, Message = d.Message?.Trim(), Status = Enum.Parse<OfferStatus>(d.Status) };
    private static OfferDto ToDto(Offer x) => new(x.OfferId, x.SafetyRequestId, x.FireSpecialistId, x.Price, x.Message, x.Status.ToString(), x.CreatedAt);
}
