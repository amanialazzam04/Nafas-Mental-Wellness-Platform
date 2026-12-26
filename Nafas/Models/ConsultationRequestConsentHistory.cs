namespace Nafas.Models;

public partial class ConsultationRequestConsentHistory
{
    public long ConsentEventId { get; set; }
    public int ConsultationRequestId { get; set; }
    public int PersonalUserId { get; set; }
    public string ConsentDecision { get; set; } = null!;
    public int ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; }

    public virtual ConsultationRequest Request { get; set; } = null!;
}
