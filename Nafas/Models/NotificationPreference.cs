namespace Nafas.Models;

public partial class NotificationPreference
{
    public int UserId { get; set; }
    public string NotificationType { get; set; } = null!;
    public bool IsEnabled { get; set; }
    public DateTime UpdatedAt { get; set; }
}
