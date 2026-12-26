namespace Nafas.Models;

public class CareRelationshipAgreement
{
    public long AgreementEventId { get; set; }
    public int SourceConsultationRequestId { get; set; }
    public int PersonalUserId { get; set; }
    public int TherapistUserId { get; set; }
    public int ActorUserId { get; set; }
    public string Decision { get; set; } = "";
    public string? Reason { get; set; }
    public DateTime ChangedAt { get; set; }
}
public class ClinicalNoteRevision
{
    public long RevisionId { get; set; }
    public int ClinicalNoteId { get; set; }
    public int RevisionNumber { get; set; }
    public string NoteText { get; set; } = "";
    public int AuthorTherapistUserId { get; set; }
    public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
public class GroupParticipationStatusHistory
{
    public long StatusHistoryId { get; set; }
    public int ParticipationId { get; set; }
    public string? PreviousStatus { get; set; }
    public string NewStatus { get; set; } = "";
    public int? ActorUserId { get; set; }
    public string OperationCode { get; set; } = "";
    public string? Reason { get; set; }
    public DateTime ChangedAt { get; set; }
}
public sealed class AgreementInput
{
    public int RequestId { get; set; }
    public string Decision { get; set; } = "";
    public string? Reason { get; set; }
}
public sealed class AmendmentInput
{
    public int ClinicalNoteId { get; set; }
    public string NoteText { get; set; } = "";
    public string Reason { get; set; } = "";
}
public sealed class AgreementRow
{
    public int RequestId { get; set; }
    public string? OwnDecision { get; set; }
    public string? OtherDecision { get; set; }
}
public sealed class TherapistWorkspace
{
    public List<SessionRow> MediaSessions { get; set; } = [];
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string Name { get; set; } = "";
    public bool Listed { get; set; }
    public string Availability { get; set; } = "Unavailable";
    public int Pending { get; set; }
    public int Accepted { get; set; }
    public int Declined { get; set; }
    public int Withdrawn { get; set; }
    public int Upcoming { get; set; }
    public int Completed { get; set; }
    public int Clients { get; set; }
    public int FollowUps { get; set; }
    public int Groups { get; set; }
    public int PendingGroups { get; set; }
    public int ParticipationRequests { get; set; }
    public List<PriceItem> Prices { get; set; } = [];
    public List<AgreementRow> Agreements { get; set; } = [];
}
