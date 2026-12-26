using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class ChatSession
{
    public int ChatSessionId { get; set; }

    public int PersonalUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public string? SupportMode { get; set; }

    public virtual ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();

    public virtual User PersonalUser { get; set; } = null!;
}
