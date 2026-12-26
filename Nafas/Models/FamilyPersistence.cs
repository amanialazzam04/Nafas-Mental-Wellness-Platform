using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public class FamilyLearningProgress
{
    public int UserId { get; set; }
    public byte ItemType { get; set; }
    public string ItemKey { get; set; } = "";
    public DateTime? FirstViewedAtUtc { get; set; }
    public DateTime? LastViewedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? BookmarkedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}

public class FamilyPracticeAttempt
{
    public long AttemptId { get; set; }
    public int UserId { get; set; }
    public byte ItemType { get; set; } = 2;
    public string ItemKey { get; set; } = "";
    public Guid ClientRequestId { get; set; }
    public byte Mode { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public class FamilySavedCareActivity
{
    public int UserId { get; set; }
    public string ActivityKey { get; set; } = "";
    public DateTime SavedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}

