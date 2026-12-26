using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class SupportGroup
{
    public int SupportGroupId { get; set; }

    public string GroupName { get; set; } = null!;

    public string? Description { get; set; }

    public int LeaderTherapistId { get; set; }

    public string GroupStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual User LeaderTherapist { get; set; } = null!;

    public virtual ICollection<SupportGroupMembership> SupportGroupMemberships { get; set; } = new List<SupportGroupMembership>();

    public virtual ICollection<SupportGroupMessage> SupportGroupMessages { get; set; } = new List<SupportGroupMessage>();
}
