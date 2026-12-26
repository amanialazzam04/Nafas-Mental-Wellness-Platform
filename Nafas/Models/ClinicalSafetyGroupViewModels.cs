using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public class ClinicalPage
{
    public List<ClinicalNoteRevision> Revisions { get; set; } = [];
    public List<CareClient> Clients { get; set; } = [];
    public List<ClinicalNote> Notes { get; set; } = [];
}
public class ClinicalNoteInput
{
    public int? ClinicalNoteId { get; set; }
    public int PersonalUserId { get; set; }
    public int? TherapistSessionId { get; set; }
    [Required, StringLength(12000)] public string NoteText { get; set; } = "";
    public string Action { get; set; } = "draft";
}
public class GroupSessionInput
{
    public bool SaveDraft { get; set; }
    [Required, StringLength(100)] public string Title { get; set; } = "";
    [Required, StringLength(500)] public string Description { get; set; } = "";
    [Required, StringLength(100)] public string Topic { get; set; } = "";
    public DateTimeOffset StartsAt { get; set; }
    [Range(15, 180)] public int DurationMinutes { get; set; }
    [Range(2, 30)] public short Capacity { get; set; }
    [Range(typeof(decimal), "0.001", "99999999.999")] public decimal Price { get; set; }
}
public class GroupPage
{
    public GroupSession? Revision { get; set; }
    public List<GroupSession> Sessions { get; set; } = [];
    public List<GroupSessionReview> Reviews { get; set; } = [];
    public List<GroupSessionParticipation> Participants { get; set; } = [];
    public Dictionary<int, string> TherapistNames { get; set; } = [];
    public HashSet<int> EligibleTherapists { get; set; } = [];
}
public class SafetyPage
{
    public List<SafetyAlert> Alerts { get; set; } = [];
    public List<SafetyAlertReview> Reviews { get; set; } = [];
    public List<TherapistFollowUp> FollowUps { get; set; } = [];
    public List<EligibleTherapist> Therapists { get; set; } = [];
    public List<AuditLog> Audit { get; set; } = [];
    public bool CanReview { get; set; }
    public bool CanAssign { get; set; }
}
public record EligibleTherapist(int Id, string Name);
public record FollowUpItem(TherapistFollowUp FollowUp, string Summary);
public record GroupDirectoryItem(int Id, string Title, string Topic, string Description, string Therapist,
    DateTimeOffset Start, DateTimeOffset End, decimal Price, int Available, string? ParticipationStatus, int? ParticipationId, bool Paid);
public class GroupDirectoryPage
{
    public List<GroupDirectoryItem> Items { get; set; } = [];
    public bool Eligible { get; set; }
}

