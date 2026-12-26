namespace Nafas.Models;

public partial class SubscriptionPlan
{
    public int PlanId { get; set; }
    public string PlanCode { get; set; } = null!;
    public int PlanVersion { get; set; }
    public string SubscriptionType { get; set; } = null!;
    public string BillingPeriodCode { get; set; } = null!;
    public decimal Price { get; set; }
    public string CurrencyCode { get; set; } = null!;
    public string PlanStatus { get; set; } = null!;
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public int? CreatedByAdminUserId { get; set; }
    public int? ApprovedByAdminUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
