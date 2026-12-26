using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class ConsultationInput
{
    [Range(1, int.MaxValue)] public int TherapistUserId { get; set; }
    public int? ConnectionId { get; set; }
    [Required, StringLength(120)] public string Topic { get; set; } = "";
    [StringLength(1000)] public string? Message { get; set; }
    [Required] public string Format { get; set; } = "";
    [Required] public DateTime? PreferredLocalDateTime { get; set; }
}

public sealed class ConsultationRow
{
    public int Id { get; init; }
    public string Requester { get; init; } = "";
    public string Beneficiary { get; init; } = "";
    public string Therapist { get; init; } = "";
    public string Topic { get; init; } = "";
    public string? Message { get; init; }
    public string Status { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public DateTime? DecisionAt { get; init; }
    public string? Format { get; init; }
    public DateTimeOffset? Preferred { get; init; }
    public decimal? Amount { get; init; }
    public string? Currency { get; init; }
    public short? Duration { get; init; }
    public string? Consent { get; init; }
    public bool CanViewPaymentStatus { get; init; }
    public string? PaymentStatus { get; init; }
    public bool CanPay { get; init; }
    public bool CanReview { get; init; }
    public bool CanConsent { get; init; }
    public bool CanRevoke { get; init; }
    public bool RequiresBeneficiaryConsent { get; init; }
}

public sealed class ConsultationPage
{
    public List<AgreementRow> Agreements { get; set; } = [];
    public GroupDirectoryPage GroupDirectory { get; set; } = new();
    public List<ConsultationRow> Requests { get; init; } = [];
    public List<DirectoryTherapist> Directory { get; init; } = [];
    public List<FamilyConsultationConnectionOption> Connections { get; init; } = [];
    public List<SessionRow> Sessions { get; init; } = [];
    public string? Feedback { get; init; }
}

public sealed class SessionRow
{
    public bool CanViewPaymentStatus { get; init; }
    public string? PaymentStatus { get; init; }
    public bool CanOpenMedia { get; set; }
    public int Id { get; init; }
    public int RequestId { get; init; }
    public string Therapist { get; init; } = "";
    public string Beneficiary { get; init; } = "";
    public DateTimeOffset Start { get; init; }
    public DateTimeOffset End { get; init; }
    public string Status { get; init; } = "";
}

public sealed class CareRecordsPage
{
    public bool SessionsOnly { get; init; }
    public List<ConsultationRow> Requests { get; init; } = [];
    public List<SessionRow> Sessions { get; init; } = [];
    public List<CareClient> Clients { get; init; } = [];
    public string? Feedback { get; init; }
}
public sealed class CareClient
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
}
