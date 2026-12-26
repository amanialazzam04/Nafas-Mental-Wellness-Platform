using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class SupportGroupMembership
{
    public int MembershipId { get; set; }

    public int SupportGroupId { get; set; }

    public int PersonalUserId { get; set; }

    public DateTime MembershipStartAt { get; set; }

    public DateTime? MembershipEndAt { get; set; }

    public virtual User PersonalUser { get; set; } = null!;

    public virtual SupportGroup SupportGroup { get; set; } = null!;

    public virtual ICollection<SupportGroupMessage> SupportGroupMessages { get; set; } = new List<SupportGroupMessage>();
}
