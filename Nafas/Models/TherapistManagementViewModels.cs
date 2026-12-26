namespace Nafas.Models;

public sealed class TherapistManagementViewModel
{
    public string SearchTerm { get; set; } = string.Empty;
    public string StatusFilter { get; set; } = "All";
    public IReadOnlyList<TherapistApplicationListItemViewModel> Applications { get; set; } = [];
}

public sealed class TherapistApplicationListItemViewModel
{
    public int ApplicationId { get; set; }
    public string TherapistName { get; set; } = string.Empty;
    public string TherapistEmail { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public string ProfessionalTitle { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public short? YearsExperience { get; set; }
    public int ApplicationNumber { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string CurrentStatus { get; set; } = "Unknown";
    public DateTime? StatusChangedAt { get; set; }
    public bool IsLatestApplication { get; set; }
}

public sealed class TherapistApplicationDetailsViewModel
{
    public int ApplicationId { get; set; }
    public int TherapistUserId { get; set; }
    public string TherapistName { get; set; } = string.Empty;
    public string TherapistEmail { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public string ProfessionalTitle { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string? ExperienceSummary { get; set; }
    public short? YearsExperience { get; set; }
    public string? Biography { get; set; }
    public string? Languages { get; set; }
    public string? ConsultationFormats { get; set; }
    public string? ClinicLocation { get; set; }
    public int ApplicationNumber { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string CurrentStatus { get; set; } = "Unknown";
    public DateTime? StatusChangedAt { get; set; }
    public bool IsLatestApplication { get; set; }
    public bool CanReviewDocuments { get; set; }
    public IReadOnlyList<TherapistCredentialReviewItemViewModel> Documents { get; set; } = [];
    public IReadOnlyList<TherapistApplicationHistoryItemViewModel> History { get; set; } = [];
}

public sealed class TherapistCredentialReviewItemViewModel
{
    public int CredentialId { get; set; }
    public string CredentialType { get; set; } = string.Empty;
    public string CredentialName { get; set; } = string.Empty;
    public string? IssuingOrganization { get; set; }
    public string? CredentialReference { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public long? FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}

public sealed class TherapistApplicationHistoryItemViewModel
{
    public int ApplicationId { get; set; }
    public int ApplicationNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string? ReviewNotes { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
}

public static class TherapistApplicationReviewRules
{
    private static readonly HashSet<string> AllowedDecisions = new(StringComparer.Ordinal)
    {
        "Approved",
        "Rejected",
        "NeedsChanges"
    };

    public static bool CanApplyDecision(string? currentStatus, bool isLatestApplication, string? decision, string? reviewReason)
    {
        if (!isLatestApplication || !string.Equals(currentStatus, "Pending", StringComparison.Ordinal)) return false;
        if (decision is null || !AllowedDecisions.Contains(decision)) return false;

        var reason = reviewReason?.Trim();
        if (reason is { Length: > 1000 }) return false;
        return decision == "Approved" || !string.IsNullOrWhiteSpace(reason);
    }
}
