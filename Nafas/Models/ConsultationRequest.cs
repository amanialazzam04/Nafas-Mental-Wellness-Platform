using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class ConsultationRequest
{
    public int ConsultationRequestId { get; set; }

    public int? PersonalUserId { get; set; }

    public int TherapistUserId { get; set; }

    public string? Topic { get; set; }

    public string? Message { get; set; }

    public DateTimeOffset? PreferredDateTime { get; set; }

    public string RequestStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int RequesterUserId { get; set; }

    public int? FamilyConnectionId { get; set; }

    public int? FamilyPermissionEventId { get; set; }

    public int? PriceReviewId { get; set; }
    public decimal? PriceAmountSnapshot { get; set; }
    public string? PriceCurrencySnapshot { get; set; }
    public short? DurationMinutesSnapshot { get; set; }

    public string? PreferredFormat { get; set; }

    public virtual User? PersonalUser { get; set; }

    public virtual User RequesterUser { get; set; } = null!;

    public virtual ICollection<TherapistSession> TherapistSessions { get; set; } = new List<TherapistSession>();

    public virtual User TherapistUser { get; set; } = null!;

    public virtual ICollection<ConsultationRequestConsentHistory> ConsentHistory { get; set; } = new List<ConsultationRequestConsentHistory>();
}
