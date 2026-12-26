using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class Role
{
    public int RoleId { get; set; }

    public string RoleName { get; set; } = null!;

    public virtual ICollection<AdminRolePermission> AdminRolePermissions { get; set; } = new List<AdminRolePermission>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
