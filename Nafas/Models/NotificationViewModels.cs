namespace Nafas.Models;

public sealed class NotificationListItemViewModel
{
    public long NotificationId { get; init; }
    public string DisplayText { get; init; } = string.Empty;
    public string TargetPath { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public bool IsRead { get; init; }
}

public sealed class NotificationListViewModel
{
    public IReadOnlyList<NotificationListItemViewModel> Items { get; init; } = [];
    public int UnreadCount { get; init; }
    public bool ReceiveEducationalTips { get; init; }
}

public sealed class FamilyDashboardViewModel
{
    public int FamilyUserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string PreferredLanguage { get; init; } = "ar";
    public bool OnboardingComplete { get; init; }
    public string? SupportingRole { get; init; }
    public IReadOnlyList<string> Goals { get; init; } = [];
    public int ConnectedLovedOnesCount { get; init; }
    public int IncomingRequestsCount { get; init; }
    public int OutgoingRequestsCount { get; init; }
    public int SharedDataConnectionsCount { get; init; }
    public string SharingStatus { get; init; } = "No shared data";
    public string SubscriptionStatus { get; init; } = "No subscription";
    public NotificationListViewModel Notifications { get; init; } = new();
    public IReadOnlyList<FamilyDashboardInvitationViewModel> IncomingInvitations { get; init; } = [];
    public IReadOnlyList<FamilyDashboardInvitationViewModel> OutgoingInvitations { get; init; } = [];
    public IReadOnlyList<FamilyDashboardWellnessViewModel> SharedWellness { get; init; } = [];
    public IReadOnlyList<FamilyDashboardSupportUsageViewModel> SupportUsage { get; init; } = [];
    public IReadOnlyList<FamilyConsultationRequestItem> ConsultationRequests { get; init; } = [];
    public IReadOnlyList<FamilyDashboardSessionViewModel> UpcomingSessions { get; init; } = [];
}

public sealed class FamilyDashboardInvitationViewModel
{
    public int ConnectionId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
}

public sealed class FamilyDashboardWellnessViewModel
{
    public int ConnectionId { get; init; }
    public string PersonalDisplayName { get; init; } = string.Empty;
    public string MoodStatus { get; init; } = "Permission not granted";
    public IReadOnlyList<SharedMoodCount> MoodCounts { get; init; } = [];
    public string ActivityStatus { get; init; } = "Permission not granted";
    public int ActivityTotalCount { get; init; }
    public int ActivityCompletedCount { get; init; }
}

public sealed class FamilyDashboardSupportUsageViewModel
{
    public int ConnectionId { get; init; }
    public string PersonalDisplayName { get; init; } = string.Empty;
    public int SentToday { get; init; }
    public int RemainingToday { get; init; }
    public bool CanSendToday => RemainingToday > 0;
}

public sealed class FamilyDashboardSessionViewModel
{
    public int SessionId { get; init; }
    public DateTimeOffset SessionStartAt { get; init; }
    public DateTimeOffset SessionEndAt { get; init; }
    public string SessionStatus { get; init; } = string.Empty;
}

public sealed class PersonalDashboardViewModel
{
    public NotificationListViewModel Notifications { get; init; } = new();
    public IReadOnlyList<SupportMessageItemViewModel> SupportMessages { get; init; } = [];
    public IReadOnlyList<SupportMessageItemViewModel> SupportMessageHistory { get; init; } = [];
}

public sealed class NotificationPreferenceInputModel
{
    public bool EducationalTipsEnabled { get; set; }
}
