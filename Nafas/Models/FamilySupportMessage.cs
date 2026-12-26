namespace Nafas.Models;

public partial class FamilySupportMessage
{
    public long FamilySupportMessageId { get; set; }
    public int ConnectionId { get; set; }
    public int SenderUserId { get; set; }
    public int RecipientUserId { get; set; }
    public string MessageCode { get; set; } = null!;
    public DateTime SentAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? DismissedAt { get; set; }
    public DateTime? AppreciatedAt { get; set; }
}
