using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class AdminPermissionAssignment
{
    public long PermissionAssignmentId { get; set; }

    public int AdminUserId { get; set; }

    public int PermissionId { get; set; }

    public int GrantedByAdminUserId { get; set; }

    public DateTime GrantedAt { get; set; }

    public int? RevokedByAdminUserId { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string Reason { get; set; } = null!;

    public virtual User AdminUser { get; set; } = null!;

    public virtual User GrantedByAdminUser { get; set; } = null!;

    public virtual AdminPermission Permission { get; set; } = null!;

    public virtual User? RevokedByAdminUser { get; set; }
}
