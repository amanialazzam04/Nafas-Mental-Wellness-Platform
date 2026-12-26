using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class MoodEntry
{
    public int MoodEntryId { get; set; }

    public int UserId { get; set; }

    public string MoodValue { get; set; } = null!;

    public string? Reflection { get; set; }

    public DateTime RecordedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
