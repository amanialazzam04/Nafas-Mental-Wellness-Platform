namespace Nafas.Models;

public sealed class AdminPermissionManagementViewModel
{
    public List<AdminAccountRow> Admins { get; set; } = [];
    public List<AdminPermission> Permissions { get; set; } = [];
    public List<AdminPermissionAssignmentRow> Assignments { get; set; } = [];
}

public sealed class AdminAccountRow
{
    public int UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
}

public sealed class AdminPermissionAssignmentRow
{
    public long PermissionAssignmentId { get; set; }
    public string AdminName { get; set; } = string.Empty;
    public string PermissionCode { get; set; } = string.Empty;
    public string GrantedByName { get; set; } = string.Empty;
    public DateTime GrantedAt { get; set; }
    public string? RevokedByName { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class AdminUserManagementViewModel
{
    public List<AdminUserRow> Users { get; set; } = [];
}

public sealed class AdminUserRow
{
    public int UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class AdminAuditLogRow
{
    public DateTime OccurredAt { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string ActionCode { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Reason { get; set; }
}
