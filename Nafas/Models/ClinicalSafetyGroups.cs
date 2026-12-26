namespace Nafas.Models;

public class ClinicalNote
{
    public int ClinicalNoteId { get; set; }
    public int TherapistUserId { get; set; }
    public int PersonalUserId { get; set; }
    public int? TherapistSessionId { get; set; }
    public string NoteText { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string Status { get; set; } = "Draft";
}
public class SafetyAlert
{
    public Guid? SourceEventId { get; set; }
    public int SafetyAlertId { get; set; }
    public int PersonalUserId { get; set; }
    public string AlertType { get; set; } = "";
    public string Severity { get; set; } = "";
    public string Source { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}
public class SafetyAlertReview
{
    public int? EscalationRecipientUserId { get; set; }
    public int? FamilyPermissionEventId { get; set; }
    public int? TherapistAssignmentId { get; set; }
    public int SafetyAlertReviewId { get; set; }
    public int SafetyAlertId { get; set; }
    public int ReviewedByAdminUserId { get; set; }
    public string Decision { get; set; } = "";
    public string ReviewNotes { get; set; } = "";
    public DateTime ReviewedAt { get; set; }
}
public class TherapistFollowUp
{
    public int? SafetyAlertReviewId { get; set; }
    public int TherapistFollowUpId { get; set; }
    public int SafetyAlertId { get; set; }
    public int TherapistUserId { get; set; }
    public int AssignedByAdminUserId { get; set; }
    public string Status { get; set; } = "Assigned";
    public DateTime DueAt { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
public class GroupSession
{
    public string LifecycleStatus { get; set; } = "Open";
    public int GroupSessionId { get; set; }
    public int TherapistUserId { get; set; }
    public int? SupportGroupId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Topic { get; set; } = "";
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public short Capacity { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "JOD";
    public int? PriceProposalId { get; set; }
    public string PublicationStatus { get; set; } = "Draft";
    public bool AudioOnly { get; set; } = true;
    public bool CameraRequired { get; set; }
    public DateTime CreatedAt { get; set; }
}
public class GroupSessionReview
{
    public int ReviewId { get; set; }
    public int GroupSessionId { get; set; }
    public string Decision { get; set; } = "";
    public int ReviewedByAdminUserId { get; set; }
    public string? ReviewReason { get; set; }
    public DateTime ReviewedAt { get; set; }
}
public class GroupSessionParticipation
{
    public int ParticipationId { get; set; }
    public int GroupSessionId { get; set; }
    public int PersonalUserId { get; set; }
    public string Status { get; set; } = "Requested";
    public string Nickname { get; set; } = "";
    public DateTime RequestedAt { get; set; }
    public int? ReviewedByTherapistUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public int? WaitlistPosition { get; set; }
    public DateTime? PaymentDeadline { get; set; }
    public DateTime CreatedAt { get; set; }
}

