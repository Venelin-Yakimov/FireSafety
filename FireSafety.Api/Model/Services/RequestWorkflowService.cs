using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.Infrastructure.Errors;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Model.Services;

/// <summary>Заявки според ролята: собственик, специалист по категория или администратор.</summary>
public sealed class RequestWorkflowService(AppDbContext db)
{
    public async Task<IReadOnlyList<RequestListItemDto>> GetListAsync(int userId, string role)
    {
        var query = db.SafetyRequests.AsNoTracking();
        if (role == AppRoles.Client)
            query = query.Where(r => r.ClientId == userId);
        else if (role == AppRoles.FireSpecialist)
            query = query.Where(r =>
                (r.Status == SafetyRequestStatus.Open && r.FireServiceType.IsActive
                    && db.SpecialistFireServiceTypes.Any(x => x.SpecialistId == userId && x.FireServiceTypeId == r.FireServiceTypeId))
                || r.Offers.Any(o => o.FireSpecialistId == userId && o.Status == OfferStatus.Accepted));

        return await query.OrderByDescending(r => r.CreatedAt)
            .Select(r => new RequestListItemDto(r.SafetyRequestId, r.Title, r.FireServiceType.Name,
                r.Status, r.CreatedAt, r.Offers.Count(o => o.Status == OfferStatus.Pending)))
            .ToListAsync();
    }

    public async Task<RequestDetailsDto> GetByIdAsync(int id, int userId, string role)
    {
        var request = await db.SafetyRequests.AsNoTracking()
            .Include(r => r.FireServiceType).Include(r => r.Client)
            .SingleOrDefaultAsync(r => r.SafetyRequestId == id)
            ?? throw NotFound("Заявката не съществува.");

        var isAcceptedSpecialist = role == AppRoles.FireSpecialist && await db.Offers.AnyAsync(o =>
            o.SafetyRequestId == id && o.FireSpecialistId == userId && o.Status == OfferStatus.Accepted);
        var canView = role == AppRoles.Admin
            || (role == AppRoles.Client && request.ClientId == userId)
            || (role == AppRoles.FireSpecialist && (isAcceptedSpecialist
                || (request.Status == SafetyRequestStatus.Open && await db.SpecialistFireServiceTypes.AnyAsync(x =>
                    x.SpecialistId == userId && x.FireServiceTypeId == request.FireServiceTypeId))));
        if (!canView) throw NotFound("Заявката не съществува.");

        var maySeePrivateData = role == AppRoles.Admin || (role == AppRoles.Client && request.ClientId == userId) || isAcceptedSpecialist;
        return new RequestDetailsDto(request.SafetyRequestId, request.Title, request.Description,
            request.FireServiceTypeId, request.FireServiceType.Name, request.Status, request.CreatedAt,
            request.Client.FullName, maySeePrivateData ? request.Client.Phone : null,
            maySeePrivateData ? request.ExactAddress : null);
    }

    public async Task<RequestDetailsDto> CreateAsync(int clientId, SafetyRequestCreateDto dto)
    {
        if (!await db.Users.AnyAsync(u => u.UserId == clientId && u.Role == UserRole.Client && !u.IsBlocked))
            throw new AppException(StatusCodes.Status403Forbidden, "Само активен клиент може да създава заявки.");
        if (!await db.FireServiceTypes.AnyAsync(t => t.FireServiceTypeId == dto.FireServiceTypeId && t.IsActive))
            throw new AppException(StatusCodes.Status400BadRequest, "Изберете активен вид услуга.");

        var request = new SafetyRequest
        {
            ClientId = clientId, FireServiceTypeId = dto.FireServiceTypeId,
            Title = dto.Title.Trim(), Description = dto.Description.Trim(), ExactAddress = dto.ExactAddress.Trim()
        };
        db.SafetyRequests.Add(request);
        await db.SaveChangesAsync();
        return await GetByIdAsync(request.SafetyRequestId, clientId, AppRoles.Client);
    }

    public async Task UpdateAsync(int id, int clientId, SafetyRequestCreateDto dto)
    {
        await EnsureOwnerAsync(id, clientId);
        if (!await db.FireServiceTypes.AnyAsync(t => t.FireServiceTypeId == dto.FireServiceTypeId && t.IsActive))
            throw new AppException(StatusCodes.Status400BadRequest, "Изберете активен вид услуга.");
        var updated = await db.SafetyRequests.Where(r => r.SafetyRequestId == id && r.Status == SafetyRequestStatus.Open)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.FireServiceTypeId, dto.FireServiceTypeId)
                .SetProperty(r => r.Title, dto.Title.Trim()).SetProperty(r => r.Description, dto.Description.Trim())
                .SetProperty(r => r.ExactAddress, dto.ExactAddress.Trim()));
        if (updated == 0) throw NotOpen();
    }

    public async Task CancelAsync(int id, int clientId)
    {
        await EnsureOwnerAsync(id, clientId);
        await using var tx = await db.Database.BeginTransactionAsync();
        var changed = await db.SafetyRequests.Where(r => r.SafetyRequestId == id && r.Status == SafetyRequestStatus.Open)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, SafetyRequestStatus.Cancelled));
        if (changed == 0) throw NotOpen();
        await db.Offers.Where(o => o.SafetyRequestId == id && o.Status == OfferStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OfferStatus.Rejected));
        await tx.CommitAsync();
    }

    public async Task CompleteAsync(int id, int specialistId)
    {
        var isAssigned = await db.Offers.AnyAsync(o => o.SafetyRequestId == id
            && o.FireSpecialistId == specialistId && o.Status == OfferStatus.Accepted);
        if (!isAssigned) throw NotFound("Тази работа не е възложена на вас.");
        var changed = await db.SafetyRequests.Where(r => r.SafetyRequestId == id && r.Status == SafetyRequestStatus.Assigned)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, SafetyRequestStatus.Completed));
        if (changed == 0) throw new AppException(StatusCodes.Status409Conflict, "Заявката не е в процес на изпълнение.");
    }

    public async Task<ReviewDto> AddReviewAsync(int id, int clientId, ReviewCreateDto dto)
    {
        var comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim();
        await db.Database.ExecuteSqlAsync($"EXEC dbo.usp_AddReview @SafetyRequestId = {id}, @ClientId = {clientId}, @Rating = {dto.Rating}, @Comment = {comment}");
        return await db.Reviews.AsNoTracking().Where(r => r.SafetyRequestId == id)
            .Select(r => new ReviewDto(r.ReviewId, r.SafetyRequestId, r.Rating, r.Comment, r.CreatedAt)).SingleAsync();
    }

    private async Task EnsureOwnerAsync(int id, int clientId)
    {
        var owner = await db.SafetyRequests.Where(r => r.SafetyRequestId == id).Select(r => (int?)r.ClientId).SingleOrDefaultAsync()
            ?? throw NotFound("Заявката не съществува.");
        if (owner != clientId) throw new AppException(StatusCodes.Status403Forbidden, "Това не е ваша заявка.");
    }

    private static AppException NotFound(string message) => new(StatusCodes.Status404NotFound, message);
    private static AppException NotOpen() => new(StatusCodes.Status409Conflict, "Заявката вече не е отворена.");
}
