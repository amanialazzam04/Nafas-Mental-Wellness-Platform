using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class AdminPermission
{
    public int PermissionId { get; set; }

    public string PermissionCode { get; set; } = null!;

    public string Description { get; set; } = null!;

    public virtual ICollection<AdminPermissionAssignment> AdminPermissionAssignments { get; set; } = new List<AdminPermissionAssignment>();

    public virtual ICollection<AdminRolePermission> AdminRolePermissions { get; set; } = new List<AdminRolePermission>();
}
