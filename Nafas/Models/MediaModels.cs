namespace Nafas.Models;

public class MediaRoom
{
    public long MediaRoomId { get; set; }
    public int? TherapistSessionId { get; set; }
    public int? GroupSessionId { get; set; }
    public string RoomKey { get; set; } = "";
    public string State { get; set; } = "Waiting";
    public DateTimeOffset OpensAt { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsCurrent { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
public class MediaParticipant
{
    public long MediaParticipantId { get; set; }
    public long MediaRoomId { get; set; }
    public int UserId { get; set; }
    public string ParticipantKey { get; set; } = "";
    public string DisplayAlias { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
public class MediaAttendanceInterval
{
    public long AttendanceIntervalId { get; set; }
    public long MediaParticipantId { get; set; }
    public string ProviderParticipantSid { get; set; } = "";
    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
    public string? LeaveReason { get; set; }
    public DateTime CreatedAt { get; set; }
}
public class MediaWebhookEvent
{
    public long MediaWebhookEventId { get; set; }
    public string ProviderEventId { get; set; } = "";
    public long? MediaRoomId { get; set; }
    public string EventType { get; set; } = "";
    public DateTime OccurredAt { get; set; }
    public DateTime ReceivedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string ProcessingStatus { get; set; } = "Received";
    public long? MediaParticipantId { get; set; }
    public string? ProviderParticipantSid { get; set; }
}
public class MediaModerationEvent
{
    public long MediaModerationEventId { get; set; }
    public long MediaRoomId { get; set; }
    public int ActorUserId { get; set; }
    public long TargetParticipantId { get; set; }
    public string Action { get; set; } = "";
    public DateTime OccurredAt { get; set; }
    public string Outcome { get; set; } = "Requested";
    public Guid OperationKey { get; set; }
}
