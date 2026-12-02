using System.ComponentModel.DataAnnotations;

namespace FireSafety.Api.View.DTOs;

public sealed record UserAdminDto(int UserId, string Email, string FullName, string? Phone, string Role, bool IsBlocked, DateTime CreatedAt);
public sealed class UserAdminUpsertDto
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(120, MinimumLength = 2)] public string FullName { get; set; } = "";
    [StringLength(30)] public string? Phone { get; set; }
    [Required, RegularExpression("^(Client|FireSpecialist|Admin)$")] public string Role { get; set; } = "Client";
    [StringLength(100, MinimumLength = 8)] public string? Password { get; set; }
}

public sealed record SpecialistServiceDto(int SpecialistId, int FireServiceTypeId);
public sealed class SpecialistServiceUpsertDto
{
    [Range(1, int.MaxValue)] public int SpecialistId { get; set; }
    [Range(1, int.MaxValue)] public int FireServiceTypeId { get; set; }
}

public sealed record SafetyRequestDto(int SafetyRequestId, int ClientId, int FireServiceTypeId, string Title, string Description, string ExactAddress, string Status, DateTime CreatedAt);
public sealed class SafetyRequestUpsertDto
{
    [Range(1, int.MaxValue)] public int ClientId { get; set; }
    [Range(1, int.MaxValue)] public int FireServiceTypeId { get; set; }
    [Required, StringLength(150, MinimumLength = 2)] public string Title { get; set; } = "";
    [Required, StringLength(3000, MinimumLength = 2)] public string Description { get; set; } = "";
    [Required, StringLength(300, MinimumLength = 2)] public string ExactAddress { get; set; } = "";
    [RegularExpression("^(Open|Assigned|Completed|Cancelled)$")] public string Status { get; set; } = "Open";
}

public sealed record OfferDto(int OfferId, int SafetyRequestId, int FireSpecialistId, decimal Price, string? Message, string Status, DateTime CreatedAt);
public sealed class OfferUpsertDto
{
    [Range(1, int.MaxValue)] public int SafetyRequestId { get; set; }
    [Range(1, int.MaxValue)] public int FireSpecialistId { get; set; }
    [Range(typeof(decimal), "0.01", "99999999.99")] public decimal Price { get; set; }
    [StringLength(1000)] public string? Message { get; set; }
    [RegularExpression("^(Pending|Accepted|Rejected)$")] public string Status { get; set; } = "Pending";
}

public sealed record ReviewDto(int ReviewId, int SafetyRequestId, byte Rating, string? Comment, DateTime CreatedAt);
public sealed class ReviewUpsertDto
{
    [Range(1, int.MaxValue)] public int SafetyRequestId { get; set; }
    [Range(1, 5)] public byte Rating { get; set; }
    [StringLength(1000)] public string? Comment { get; set; }
}
