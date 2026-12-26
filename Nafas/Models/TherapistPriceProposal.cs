namespace Nafas.Models;

public class TherapistPriceProposal
{
    public int PriceProposalId { get; set; }
    public int TherapistUserId { get; set; }
    public string ServiceType { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    public short DurationMinutes { get; set; }
    public DateTime SubmittedAt { get; set; }
}