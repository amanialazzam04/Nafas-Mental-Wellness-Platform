using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class FamilyPermissionConnectionViewModel
{
    public int ConnectionId { get; init; }
    public int OtherUserId { get; init; }
    public string OtherUserName { get; init; } = string.Empty;
    public string OtherUserEmail { get; init; } = string.Empty;
    public bool IsAvailable { get; init; }
    public bool CanSendSupportMessage { get; set; }
    public int SupportMessagesRemainingToday { get; set; }
    public IReadOnlyList<SupportMessagePresetViewModel> SupportMessagePresets { get; set; } = [];
    public IReadOnlyList<FamilyPermissionItemViewModel> Permissions { get; init; } = [];
}

public sealed class FamilyPermissionItemViewModel
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool IsEnabled { get; init; }
    public bool WasRevoked { get; init; }
    public string PermissionStatus { get; init; } = string.Empty;
    public string FeatureStatus { get; init; } = string.Empty;
    public bool CanOpenSharedWellness { get; init; }
    public IReadOnlyList<FamilyPermissionHistoryItemViewModel> History { get; init; } = [];
}

public sealed class FamilyPermissionHistoryItemViewModel
{
    public string Action { get; init; } = string.Empty;
    public DateTime ChangedAtUtc { get; init; }
}

public sealed class FamilyPermissionUpdateInputModel
{
    [Range(1, int.MaxValue)]
    public int ConnectionId { get; set; }

    [Required]
    [StringLength(30)]
    public string PermissionCode { get; set; } = string.Empty;

    public bool Enable { get; set; }
}
