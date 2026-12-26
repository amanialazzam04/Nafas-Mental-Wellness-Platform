using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed record AdminMetric(string Label, int Count);
public sealed record AdminTrendPoint(string Month, decimal Value);
public sealed record AdminTrend(string Label, List<AdminTrendPoint> Points);
public sealed record AdminActivity(string Action, DateTime OccurredAt);
public sealed class AdminMetricsPage
{
    public List<AdminMetric> Metrics { get; set; } = [];
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Error { get; set; }
    public bool HasFinance { get; set; }
    public decimal? VerifiedRevenue { get; set; }
    public decimal? DemoVerifiedPayments { get; set; }
    public List<AdminTrend> Trends { get; set; } = [];
    public List<AdminActivity> RecentActivity { get; set; } = [];
    public decimal? SettledCommission { get; set; }
    public decimal? SettledTherapistNet { get; set; }
}
public sealed record AdminConnectionRow(int Id, int PersonalId, int FamilyId, int RequestedBy,
    string Status, DateTime RequestedAt, DateTime? EndedAt, string MoodConsent, string ActivityConsent);
public sealed class AdminProfileInput
{
    [Required, StringLength(100, MinimumLength = 2)] public string DisplayName { get; set; } = "";
    [Required] public string Language { get; set; } = "";
}
public sealed class AdminProfilePage
{
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Language { get; set; } = "ar";
}
public sealed class AdminAuditPage
{
    public List<AdminAuditLogRow> Rows { get; set; } = [];
    public string? Search { get; set; }
    public string? Action { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int Page { get; set; }
    public bool HasNext { get; set; }
    public string? Error { get; set; }
}
