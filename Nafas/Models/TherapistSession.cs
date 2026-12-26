using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class TherapistSession
{
    public int TherapistSessionId { get; set; }

    public int ConsultationRequestId { get; set; }
    public long? AppointmentProposalId { get; set; }
    public virtual AppointmentProposal? AppointmentProposal { get; set; }

    public DateTimeOffset SessionStartAt { get; set; }

    public DateTimeOffset SessionEndAt { get; set; }

    public string SessionStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ConsultationRequest ConsultationRequest { get; set; } = null!;
}
