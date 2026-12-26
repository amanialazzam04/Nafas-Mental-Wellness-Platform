namespace Nafas.Models;

public class PersonalOnboardingPreference
{
    public int UserId { get; set; }
    public string? SupportStyle { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
public class PersonalOnboardingGoal
{
    public int UserId { get; set; }
    public string GoalCode { get; set; } = "";
    public DateTime SelectedAt { get; set; }
}
public class PersonalOnboardingInterest
{
    public int UserId { get; set; }
    public string InterestCode { get; set; } = "";
    public DateTime SelectedAt { get; set; }
}
public class PersonalOnboardingActivity
{
    public int UserId { get; set; }
    public string ActivityCode { get; set; } = "";
    public DateTime SelectedAt { get; set; }
}
public class TrustedContact
{
    public long TrustedContactId { get; set; }
    public int OwnerUserId { get; set; }
    public string ContactName { get; set; } = "";
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string Relationship { get; set; } = "";
    public string ConsentStatus { get; set; } = "Unverified";
    public DateTime? ConsentConfirmedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
public class TherapistConversation
{
    public long ConversationId { get; set; }
    public int AssignmentId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}
public class TherapistMessage
{
    public long MessageId { get; set; }
    public long ConversationId { get; set; }
    public int SenderUserId { get; set; }
    public string MessageText { get; set; } = "";
    public DateTime SentAt { get; set; }
}
public class Payment
{
    public long PaymentId { get; set; }
    public int PayingUserId { get; set; }
    public long? SubscriptionId { get; set; }
    public int? ConsultationRequestId { get; set; }
    public int? GroupParticipationId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "JOD";
    public string Status { get; set; } = "Pending";
    public string? ProviderReference { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
}
public class Refund
{
    public long RefundId { get; set; }
    public long PaymentId { get; set; }
    public int RequestedByUserId { get; set; }
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public int? ReviewedByAdminUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ProviderRefundReference { get; set; }
    public DateTime? CompletedAt { get; set; }
}
public class PlatformCommissionRate
{
    public int CommissionRateId { get; set; }
    public decimal Percentage { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public int ConfiguredByAdminUserId { get; set; }
    public string ChangeReason { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
public class TherapistSettlement
{
    public decimal AdjustmentNetAmount { get; set; }
    public long SettlementId { get; set; }
    public int TherapistUserId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal NetAmount { get; set; }
    public string Status { get; set; } = "Draft";
    public int? ReviewedByAdminUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? PaymentReference { get; set; }
}
public class TherapistSettlementItem
{
    public long SettlementItemId { get; set; }
    public long SettlementId { get; set; }
    public long PaymentId { get; set; }
    public int CommissionRateId { get; set; }
    public decimal CommissionPercentage { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal NetAmount { get; set; }
}

