using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.Infrastructure.Errors;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Api.Controllers;

[ApiController, Route("api/v1/users"), Authorize(Roles = AppRoles.Admin)]
public sealed class UsersController(AppDbContext db, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserAdminDto>>> GetAll() => Ok((await db.Users.AsNoTracking().OrderBy(x => x.UserId).ToListAsync()).Select(ToDto));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserAdminDto>> Get(int id) { var x = await db.Users.FindAsync(id); return x is null ? NotFound() : Ok(ToDto(x)); }

    [HttpPost]
    public async Task<ActionResult<UserAdminDto>> Create(UserAdminUpsertDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Password)) return BadRequest("Паролата е задължителна при създаване.");
        var x = new User { Email = dto.Email.Trim().ToLowerInvariant(), FullName = dto.FullName.Trim(), Phone = dto.Phone?.Trim(), Role = Enum.Parse<UserRole>(dto.Role) };
        x.PasswordHash = hasher.HashPassword(x, dto.Password); db.Users.Add(x); await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = x.UserId }, ToDto(x));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UserAdminUpsertDto dto)
    {
        var x = await db.Users.FindAsync(id); if (x is null) return NotFound();
        x.Email = dto.Email.Trim().ToLowerInvariant(); x.FullName = dto.FullName.Trim(); x.Phone = dto.Phone?.Trim(); x.Role = Enum.Parse<UserRole>(dto.Role);
        if (!string.IsNullOrWhiteSpace(dto.Password)) x.PasswordHash = hasher.HashPassword(x, dto.Password);
        await db.SaveChangesAsync(); return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var x = await db.Users.FindAsync(id); if (x is null) return NotFound();
        db.Users.Remove(x); await db.SaveChangesAsync(); return NoContent();
    }

    private static UserAdminDto ToDto(User x) => new(x.UserId, x.Email, x.FullName, x.Phone, x.Role.ToString(), x.IsBlocked, x.CreatedAt);
}
