using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.Infrastructure.Errors;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Model.Services;

/// <summary>Операции за администратор: преглед и блокиране на потребители.</summary>
public sealed class AdminService(AppDbContext db)
{
    public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(string? role, bool? blocked)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(role))
        {
            if (!Enum.TryParse<UserRole>(role, ignoreCase: true, out var parsedRole))
                throw new AppException(StatusCodes.Status400BadRequest, "Невалидна роля.");
            query = query.Where(u => u.Role == parsedRole);
        }
        if (blocked is not null) query = query.Where(u => u.IsBlocked == blocked.Value);
        var users = await query.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync();
        return users.Select(u => new AdminUserDto(u.UserId, u.Email, u.FullName, u.Phone,
            u.Role.ToString(), u.IsBlocked, u.CreatedAt)).ToList();
    }

    public async Task SetBlockedAsync(int adminId, int userId, bool isBlocked)
    {
        if (adminId == userId)
            throw new AppException(StatusCodes.Status409Conflict, "Не можете да блокирате собствения си акаунт.");
        var role = await db.Users.Where(u => u.UserId == userId).Select(u => (UserRole?)u.Role).SingleOrDefaultAsync()
            ?? throw new AppException(StatusCodes.Status404NotFound, "Потребителят не съществува.");
        if (role == UserRole.Admin)
            throw new AppException(StatusCodes.Status409Conflict, "Администраторски акаунт не може да бъде блокиран.");
        await db.Users.Where(u => u.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsBlocked, isBlocked));
    }
}
