using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class SupportGroupMessage
{
    public int SupportGroupMessageId { get; set; }

    public int SupportGroupId { get; set; }

    public int? MembershipId { get; set; }

    public int? TherapistLeaderUserId { get; set; }

    public string MessageContent { get; set; } = null!;

    public DateTime SentAt { get; set; }

    public virtual SupportGroupMembership? Membership { get; set; }

    public virtual SupportGroup SupportGroup { get; set; } = null!;

    public virtual User? TherapistLeaderUser { get; set; }
}
