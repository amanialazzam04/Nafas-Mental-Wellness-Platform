namespace Nafas.Models;

public partial class FamilyConnectionPermissionHistory
{
    public int PermissionEventId { get; set; }
    public int ConnectionId { get; set; }
    public string PermissionType { get; set; } = null!;
    public string PermissionAction { get; set; } = null!;
    public DateTime ChangedAt { get; set; }
    public int ChangedByUserId { get; set; }
}
