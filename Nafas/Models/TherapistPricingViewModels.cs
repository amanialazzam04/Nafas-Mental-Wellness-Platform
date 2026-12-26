using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class PriceItem
{
    public int ProposalId { get; init; }
    public int? ReviewId { get; init; }
    public string ServiceType { get; init; } = "";
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "";
    public short Duration { get; init; }
    public DateTime SubmittedAt { get; init; }
    public string Decision { get; init; } = "Pending";
    public string? Notes { get; init; }
    public DateTime? ReviewedAt { get; init; }
    public bool IsEffective { get; set; }
    public List<PriceDecisionItem> History { get; init; } = [];
}
public sealed class TherapistSettingsModel
{
    public string DisplayName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Title { get; init; } = "";
    public string Specialization { get; init; } = "";
    public string? Experience { get; init; }
    public short? YearsExperience { get; init; }
    public string? Biography { get; init; }
    public string? Formats { get; init; }
    public string? Languages { get; init; }
    public bool Listed { get; init; }
    public string Availability { get; init; } = "Unavailable";
    public List<PriceItem> Prices { get; init; } = [];
}
public sealed class PriceProposalInput
{
    [Required] public string ServiceType { get; set; } = "";
    [Range(typeof(decimal), "0.001", "99999999.999")] public decimal Amount { get; set; }
    [Range(1, 32767)] public short DurationMinutes { get; set; }
    [Required] public string Currency { get; set; } = "";
}
public sealed class PriceReviewInput
{
    public int ProposalId { get; set; }
    [Required] public string Decision { get; set; } = "";
    [MaxLength(1000)] public string? Notes { get; set; }
}
public sealed class DirectoryTherapist
{
    public bool OffersInPerson { get; init; }
    public int TherapistId { get; init; }
    public string Name { get; init; } = "";
    public string Title { get; init; } = "";
    public string Specialization { get; init; } = "";
    public string? Biography { get; init; }
    public string? Languages { get; init; }
    public string? Formats { get; init; }
    public string Availability { get; init; } = "";
    public bool BookingEligible { get; init; }
    public List<PriceItem> Prices { get; init; } = [];
    public List<DirectoryAvailabilityWindow> AvailabilityWindows { get; init; } = [];
}
public sealed record DirectoryAvailabilityWindow(DateTimeOffset Start, DateTimeOffset End);
public sealed class AdminPriceItem
{
    public string TherapistName { get; init; } = "";
    public int TherapistId { get; init; }
    public PriceItem Price { get; init; } = new();
    public PriceItem? Current { get; init; }
}public sealed record PriceDecisionItem(string Decision, string? Notes, DateTime ReviewedAt);

