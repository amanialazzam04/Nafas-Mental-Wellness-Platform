namespace Nafas.Models;

public class TherapistAvailabilityWindow
{
    public int AvailabilityWindowId { get; set; }
    public int TherapistUserId { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public virtual User TherapistUser { get; set; } = null!;
}

public class AppointmentProposal
{
    public int? ReplacesSessionId { get; set; }
    public long ProposalId { get; set; }
    public int ConsultationRequestId { get; set; }
    public int TherapistUserId { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public virtual ConsultationRequest ConsultationRequest { get; set; } = null!;
    public virtual User TherapistUser { get; set; } = null!;
    public virtual ICollection<AppointmentDecisionHistory> Decisions { get; set; } = new List<AppointmentDecisionHistory>();
    public virtual TherapistSession? Session { get; set; }
}

public class AppointmentDecisionHistory
{
    public long DecisionId { get; set; }
    public long ProposalId { get; set; }
    public int ActorUserId { get; set; }
    public string Decision { get; set; } = "";
    public DateTime ChangedAt { get; set; }
    public virtual AppointmentProposal Proposal { get; set; } = null!;
    public virtual User ActorUser { get; set; } = null!;
}


