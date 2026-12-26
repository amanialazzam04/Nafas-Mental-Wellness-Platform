using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class FamilyConnection
{
    public int ConnectionId { get; set; }

    public int FamilyUserId { get; set; }

    public int PersonalUserId { get; set; }

    public string ConnectionStatus { get; set; } = null!;

    public DateTime RequestedAt { get; set; }

    public DateTime? RespondedAt { get; set; }

    public int RequestedByUserId { get; set; }

    public int? RespondedByUserId { get; set; }

    public int? EndedByUserId { get; set; }

    public DateTime? EndedAt { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<FamilySharingConsentHistory> FamilySharingConsentHistories { get; set; } = new List<FamilySharingConsentHistory>();

    public virtual User FamilyUser { get; set; } = null!;

    public virtual User PersonalUser { get; set; } = null!;
}
