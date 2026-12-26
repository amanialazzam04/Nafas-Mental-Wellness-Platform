namespace Nafas.Models;

public sealed class AiProcessingConsentEvent
{
    public long EventId { get; set; }
    public int? UserId { get; set; }
    public string FeatureCode { get; set; } = null!;
    public string ScopeVersion { get; set; } = null!;
    public byte Decision { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public DateTime? DetachedAtUtc { get; set; }
}

public sealed class AiRequest
{
    public Guid RequestId { get; set; }
    public int UserId { get; set; }
    public Guid ClientRequestId { get; set; }
    public string FeatureCode { get; set; } = null!;
    public long ConsentEventId { get; set; }
    public string ConsentScopeVersion { get; set; } = null!;
    public byte ConsentDecision { get; set; } = 1;
    public int? ChatSessionId { get; set; }
    public int? JournalEntryId { get; set; }
    public string State { get; set; } = null!;
    public string? ResultCode { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? CancelRequestedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}
