using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class FamilyConnectionManagementViewModel
{
    public string Feedback { get; set; } = string.Empty;
    public IReadOnlyList<FamilyPermissionConnectionViewModel> PermissionConnections { get; set; } = [];
    public IReadOnlyList<FamilyConnectionListItemViewModel> Incoming { get; set; } = [];
    public IReadOnlyList<FamilyConnectionListItemViewModel> Outgoing { get; set; } = [];
    public IReadOnlyList<FamilyConnectionListItemViewModel> Accepted { get; set; } = [];
    public IReadOnlyList<FamilyConnectionListItemViewModel> History { get; set; } = [];
}

public sealed class FamilyConnectionListItemViewModel
{
    public int ConnectionId { get; init; }
    public string OtherUserName { get; init; } = string.Empty;
    public string OtherUserEmail { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime RequestedAt { get; init; }
    public bool IsIncoming { get; init; }
    public bool IsOutgoing { get; init; }
}

public sealed class FamilyConnectionRequestInputModel
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;
}

public sealed class FamilyConnectionTransitionInputModel
{
    [Range(1, int.MaxValue)]
    public int ConnectionId { get; set; }

    [Required]
    public string Action { get; set; } = string.Empty;
}
