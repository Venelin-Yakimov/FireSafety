using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.Infrastructure.Errors;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Data;
using FireSafety.Model.Entities;
using Microsoft.EntityFrameworkCore;

namespace FireSafety.Model.Services;

/// <summary>Оферти: специалистът предлага, клиентът избира, SQL процедурата пази атомарното приемане.</summary>
public sealed class OfferWorkflowService(AppDbContext db)
{
    public async Task<IReadOnlyList<BusinessOfferDto>> GetForRequestAsync(int requestId, int userId, string role)
    {
        var clientId = await db.SafetyRequests.Where(r => r.SafetyRequestId == requestId)
            .Select(r => (int?)r.ClientId).SingleOrDefaultAsync()
            ?? throw new AppException(StatusCodes.Status404NotFound, "Заявката не съществува.");
        if (role != AppRoles.Admin && clientId != userId)
            throw new AppException(StatusCodes.Status403Forbidden, "Можете да преглеждате офертите само по своя заявка.");
        return await Project(db.Offers.Where(o => o.SafetyRequestId == requestId)).OrderBy(o => o.Price).ToListAsync();
    }

    public async Task<BusinessOfferDto> CreateAsync(int requestId, int specialistId, OfferCreateDto dto)
    {
        var request = await db.SafetyRequests.Where(r => r.SafetyRequestId == requestId)
            .Select(r => new { r.Status, r.FireServiceTypeId }).SingleOrDefaultAsync()
            ?? throw new AppException(StatusCodes.Status404NotFound, "Заявката не съществува.");
        var isEligible = await db.SpecialistFireServiceTypes.AnyAsync(x => x.SpecialistId == specialistId
            && x.FireServiceTypeId == request.FireServiceTypeId);
        if (!isEligible) throw new AppException(StatusCodes.Status403Forbidden, "Заявката не е във вашия вид услуги.");
        if (request.Status != SafetyRequestStatus.Open)
            throw new AppException(StatusCodes.Status409Conflict, "Заявката вече не е отворена.");
        if (await db.Offers.AnyAsync(o => o.SafetyRequestId == requestId && o.FireSpecialistId == specialistId))
            throw new AppException(StatusCodes.Status409Conflict, "Вече сте изпратили оферта за тази заявка.");

        var offer = new Offer { SafetyRequestId = requestId, FireSpecialistId = specialistId,
            Price = dto.Price, Message = string.IsNullOrWhiteSpace(dto.Message) ? null : dto.Message.Trim() };
        db.Offers.Add(offer);
        await db.SaveChangesAsync();
        return await Project(db.Offers.Where(o => o.OfferId == offer.OfferId)).SingleAsync();
    }

    public async Task WithdrawAsync(int offerId, int specialistId)
    {
        var authorId = await db.Offers.Where(o => o.OfferId == offerId)
            .Select(o => (int?)o.FireSpecialistId).SingleOrDefaultAsync()
            ?? throw new AppException(StatusCodes.Status404NotFound, "Офертата не съществува.");
        if (authorId != specialistId)
            throw new AppException(StatusCodes.Status403Forbidden, "Това не е ваша оферта.");
        // В схемата има Pending/Accepted/Rejected; оттеглянето се записва като Rejected.
        var updated = await db.Offers.Where(o => o.OfferId == offerId && o.Status == OfferStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OfferStatus.Rejected));
        if (updated == 0) throw new AppException(StatusCodes.Status409Conflict, "Офертата вече не чака отговор.");
    }

    public async Task<BusinessOfferDto> AcceptAsync(int offerId, int clientId)
    {
        await db.Database.ExecuteSqlAsync($"EXEC dbo.usp_AcceptOffer @OfferId = {offerId}, @ClientId = {clientId}");
        return await Project(db.Offers.Where(o => o.OfferId == offerId)).SingleAsync();
    }

    private static IQueryable<BusinessOfferDto> Project(IQueryable<Offer> offers) =>
        offers.AsNoTracking().Select(o => new BusinessOfferDto(o.OfferId, o.SafetyRequestId,
            o.FireSpecialistId, o.FireSpecialist.FullName, o.Price, o.Message, o.Status, o.CreatedAt,
            o.Status == OfferStatus.Accepted ? o.FireSpecialist.Phone : null));
}
