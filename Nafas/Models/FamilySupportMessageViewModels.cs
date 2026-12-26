using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class FamilySupportMessageSendInputModel
{
    [Range(1, int.MaxValue)]
    public int ConnectionId { get; set; }

    [Required]
    [StringLength(30)]
    public string MessageCode { get; set; } = string.Empty;
}

public sealed class PersonalSupportMessageActionInputModel
{
    [Range(1, long.MaxValue)]
    public long MessageId { get; set; }

    [Required]
    [StringLength(20)]
    public string Action { get; set; } = string.Empty;
}

public sealed class SupportMessagePresetViewModel
{
    public string Code { get; init; } = string.Empty;
    public string EnglishText { get; init; } = string.Empty;
}

public sealed class SupportMessageItemViewModel
{
    public long MessageId { get; init; }
    public string SenderDisplayName { get; init; } = string.Empty;
    public string EnglishText { get; init; } = string.Empty;
    public DateTime SentAtUtc { get; init; }
    public bool IsRead { get; init; }
    public bool IsDismissed { get; init; }
    public bool IsAppreciated { get; init; }
    public bool CanAppreciate { get; init; }
}

public enum FamilySupportMessageSendResult
{
    Sent,
    DailyLimitReached,
    NotAllowed,
    InvalidMessage,
    TemporarilyUnavailable
}

public enum PersonalSupportMessageActionResult
{
    Changed,
    Unchanged,
    NotAllowed,
    InvalidAction
}
