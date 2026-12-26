using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class JournalEntry
{
    public int JournalEntryId { get; set; }

    public int UserId { get; set; }

    public DateOnly EntryDate { get; set; }

    public string? Title { get; set; }

    public string EntryText { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
