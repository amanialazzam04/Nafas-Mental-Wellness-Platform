namespace Nafas.Models;

public class TherapistAssignment
{
    public int AssignmentId { get; set; }
    public int PersonalUserId { get; set; }
    public int TherapistUserId { get; set; }
    public int SourceConsultationRequestId { get; set; }
    public string Status { get; set; } = "";
    public DateTime AssignedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public string? Reason { get; set; }
}
