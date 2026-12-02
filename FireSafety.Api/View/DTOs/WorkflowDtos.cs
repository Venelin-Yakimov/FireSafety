using System.ComponentModel.DataAnnotations;
using FireSafety.Model.Entities;

namespace FireSafety.Api.View.DTOs;

public sealed record RequestListItemDto(
    int SafetyRequestId, string Title, string FireServiceTypeName,
    SafetyRequestStatus Status, DateTime CreatedAt, int PendingOffers);

public sealed record RequestDetailsDto(
    int SafetyRequestId, string Title, string Description, int FireServiceTypeId,
    string FireServiceTypeName, SafetyRequestStatus Status, DateTime CreatedAt,
    string ClientName, string? ClientPhone, string? ExactAddress);

/// <summary>Клиентът се идентифицира от JWT, не от тялото на заявката.</summary>
public sealed class SafetyRequestCreateDto
{
    [Range(1, int.MaxValue)] public int FireServiceTypeId { get; set; }
    [Required, StringLength(150, MinimumLength = 5)] public string Title { get; set; } = "";
    [Required, StringLength(3000, MinimumLength = 10)] public string Description { get; set; } = "";
    [Required, StringLength(300, MinimumLength = 5)] public string ExactAddress { get; set; } = "";
}

public sealed record BusinessOfferDto(
    int OfferId, int SafetyRequestId, int FireSpecialistId, string FireSpecialistName,
    decimal Price, string? Message, OfferStatus Status, DateTime CreatedAt, string? FireSpecialistPhone);

public sealed class OfferCreateDto
{
    [Range(typeof(decimal), "0.01", "99999999.99")] public decimal Price { get; set; }
    [StringLength(1000)] public string? Message { get; set; }
}

public sealed class ReviewCreateDto
{
    [Range(1, 5)] public byte Rating { get; set; }
    [StringLength(1000)] public string? Comment { get; set; }
}

public sealed record AdminUserDto(
    int UserId, string Email, string FullName, string? Phone, string Role, bool IsBlocked, DateTime CreatedAt);
