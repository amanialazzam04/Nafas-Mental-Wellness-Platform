using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class ChatMessage
{
    public int ChatMessageId { get; set; }

    public int ChatSessionId { get; set; }

    public string SenderType { get; set; } = null!;

    public string MessageContent { get; set; } = null!;

    public DateTime SentAt { get; set; }

    public virtual ChatSession ChatSession { get; set; } = null!;
}
