namespace Nafas.Models;

public class TherapistPriceReviewHistory
{
    public int PriceReviewId { get; set; }
    public int PriceProposalId { get; set; }
    public string Decision { get; set; } = null!;
    public int ReviewedByAdminUserId { get; set; }
    public string? ReviewNotes { get; set; }
    public DateTime ReviewedAt { get; set; }
}