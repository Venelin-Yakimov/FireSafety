using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Api.Controllers;

[ApiController, Route("api/v1/reviews"), Authorize(Roles = AppRoles.Admin)]
public sealed class ReviewsController(AppDbContext db) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<IReadOnlyList<ReviewDto>>> GetAll() => Ok((await db.Reviews.AsNoTracking().OrderBy(x => x.ReviewId).ToListAsync()).Select(ToDto));
    [HttpGet("{id:int}")] public async Task<IActionResult> Get(int id) { var x = await db.Reviews.FindAsync(id); return x is null ? NotFound() : Ok(ToDto(x)); }
    [HttpPost] public async Task<IActionResult> Create(ReviewUpsertDto dto) { var x = FromDto(dto); db.Add(x); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = x.ReviewId }, ToDto(x)); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id, ReviewUpsertDto dto) { var x = await db.Reviews.FindAsync(id); if (x is null) return NotFound(); x.SafetyRequestId = dto.SafetyRequestId; x.Rating = dto.Rating; x.Comment = dto.Comment?.Trim(); await db.SaveChangesAsync(); return NoContent(); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) { var x = await db.Reviews.FindAsync(id); if (x is null) return NotFound(); db.Remove(x); await db.SaveChangesAsync(); return NoContent(); }
    private static Review FromDto(ReviewUpsertDto d) => new() { SafetyRequestId = d.SafetyRequestId, Rating = d.Rating, Comment = d.Comment?.Trim() };
    private static ReviewDto ToDto(Review x) => new(x.ReviewId, x.SafetyRequestId, x.Rating, x.Comment, x.CreatedAt);
}
