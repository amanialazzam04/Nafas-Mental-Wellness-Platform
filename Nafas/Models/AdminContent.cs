using System.ComponentModel.DataAnnotations;
namespace Nafas.Models;
public class ManagedContent
{
    public long ContentId { get; set; }
    public string ContentKey { get; set; } = "";
    public int Version { get; set; }
    public string ContentType { get; set; } = "";
    public string LanguageCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public int CreatedByAdminUserId { get; set; }
    public int? UpdatedByAdminUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
}
public class SupportTicket
{
    public long TicketId { get; set; }
    public int UserId { get; set; }
    public string? ContactEmail { get; set; }
    public string Subject { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string Status { get; set; } = "Open";
    public int? AssignedAdminUserId { get; set; }
    public string? Resolution { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}
public class ModerationReport
{
    public long? ReportedTherapistMessageId { get; set; }
    public DateTime? DisclosureConfirmedAt { get; set; }
    public long ModerationReportId { get; set; }
    public int ReporterUserId { get; set; }
    public string ReportedEntityType { get; set; } = "";
    public string ReportedEntityId { get; set; } = "";
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public int? ReviewedByAdminUserId { get; set; }
    public string? ReviewReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
