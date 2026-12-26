using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class FamilyConsultationsViewModel
{
    public string Feedback { get; init; } = string.Empty;
    public bool RequestSubmissionAvailable { get; init; }
    public bool ApprovedPricingAvailable { get; init; }
    public IReadOnlyList<FamilyConsultationConnectionOption> Connections { get; init; } = [];
    public IReadOnlyList<FamilyConsultationRequestItem> Requests { get; init; } = [];
}

public sealed class FamilyConsultationConnectionOption
{
    public int ConnectionId { get; init; }
    public string PersonalDisplayName { get; init; } = string.Empty;
}

public sealed class FamilyConsultationRequestItem
{
    public int RequestId { get; init; }
    public string BeneficiaryName { get; init; } = string.Empty;
    public string Topic { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Format { get; init; }
    public DateTime? PreferredDateTimeJordan { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string? LatestConsentDecision { get; init; }
    public bool RequiresBeneficiaryConsent { get; init; }
}

public sealed class PersonalConsultationsViewModel
{
    public string Feedback { get; init; } = string.Empty;
    public IReadOnlyList<PersonalConsultationConsentItem> Requests { get; init; } = [];
}

public sealed class PersonalConsultationConsentItem
{
    public int RequestId { get; init; }
    public string RequesterName { get; init; } = string.Empty;
    public string Topic { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Format { get; init; }
    public DateTime? PreferredDateTimeJordan { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string? LatestConsentDecision { get; init; }
    public DateTime? ConsentChangedAtUtc { get; init; }
    public bool CanApprove { get; init; }
    public bool CanReject { get; init; }
    public bool CanRevoke { get; init; }
}

public sealed class FamilyConsultationRequestInputModel
{
    [Required, StringLength(30)]
    public string RequestType { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? ConnectionId { get; set; }

    [Required, StringLength(80)]
    public string Topic { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Format { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Message { get; set; }

    public DateTime? PreferredLocalDateTime { get; set; }

    [Range(1, int.MaxValue)]
    public int? TherapistUserId { get; set; }
}

public sealed class ConsultationConsentInputModel
{
    [Range(1, int.MaxValue)]
    public int RequestId { get; set; }

    [Required, StringLength(10)]
    public string Decision { get; set; } = string.Empty;
}
