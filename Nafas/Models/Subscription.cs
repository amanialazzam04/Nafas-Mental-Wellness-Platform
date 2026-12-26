namespace Nafas.Models;

public partial class Subscription
{
    public long SubscriptionId { get; set; }
    public int UserId { get; set; }
    public int PlanId { get; set; }
    public string SubscriptionType { get; set; } = null!;
    public string SubscriptionStatus { get; set; } = null!;
    public bool IsCurrent { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public string? ActivationSource { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
