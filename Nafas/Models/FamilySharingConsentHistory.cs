using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class FamilySharingConsentHistory
{
    public int ConsentEventId { get; set; }

    public int ConnectionId { get; set; }

    public int SharingCategoryId { get; set; }

    public string ConsentAction { get; set; } = null!;

    public DateTime ChangedAt { get; set; }

    public int ChangedByUserId { get; set; }

    public virtual User ChangedByUser { get; set; } = null!;

    public virtual FamilyConnection Connection { get; set; } = null!;

    public virtual SharingCategory SharingCategory { get; set; } = null!;
}
