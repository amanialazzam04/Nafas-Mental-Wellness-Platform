namespace Nafas.Models;

public partial class Notification
{
    public int? SafetyAlertReviewId { get; set; }
    public long? SettlementId { get; set; }
    public long? SupportTicketId { get; set; }
    public long? ModerationReportId { get; set; }
    public int? GroupSessionId { get; set; }
    public int? ParticipationId { get; set; }
    public long NotificationId { get; set; }
    public int RecipientUserId { get; set; }
    public string NotificationType { get; set; } = null!;
    public string ResourceKey { get; set; } = null!;
    public int? ConnectionId { get; set; }
    public int? PermissionEventId { get; set; }
    public int? FamilySharingConsentEventId { get; set; }
    public long? FamilySupportMessageId { get; set; }
    public int? ConsultationRequestId { get; set; }
    public long? SubscriptionId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? DismissedAt { get; set; }
}

