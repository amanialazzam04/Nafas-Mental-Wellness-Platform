using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class AccountStatusHistory
{
    public int AccountStatusHistoryId { get; set; }

    public int UserId { get; set; }

    public string? OldStatus { get; set; }

    public string NewStatus { get; set; } = null!;

    public string? Reason { get; set; }

    public int? ChangedByAdminUserId { get; set; }

    public DateTime ChangedAt { get; set; }

    public virtual User? ChangedByAdminUser { get; set; }

    public virtual User User { get; set; } = null!;
}
