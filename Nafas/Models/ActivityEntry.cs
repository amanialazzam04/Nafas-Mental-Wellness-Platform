using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class ActivityEntry
{
    public int ActivityEntryId { get; set; }

    public int UserId { get; set; }

    public string ActivityName { get; set; } = null!;

    public DateOnly ActivityDate { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime RecordedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
