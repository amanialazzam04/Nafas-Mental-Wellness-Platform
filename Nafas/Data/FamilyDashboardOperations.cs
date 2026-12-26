using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

/// <summary>Builds the Family dashboard from records scoped to the authenticated Family Member.</summary>
public static class FamilyDashboardOperations
{
    public static async Task<FamilyDashboardViewModel?> BuildAsync(NafasDbContext db, int familyUserId)
    {
        var user = await db.Users.AsNoTracking()
            .Include(item => item.Role)
            .Include(item => item.UserProfile)
            .SingleOrDefaultAsync(item => item.UserId == familyUserId && item.AccountStatus == "Active");
        if (user?.Role.RoleName != "Family Member" || user.UserProfile is null) return null;

        var preference = await db.FamilyOnboardingPreferences.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == familyUserId);
        var goals = await db.FamilyOnboardingGoals.AsNoTracking()
            .Where(item => item.UserId == familyUserId)
            .OrderBy(item => item.GoalCode)
            .Select(item => item.GoalCode)
            .ToListAsync();

        var connectionModel = await FamilyConnectionOperations.BuildViewModelAsync(db, familyUserId, null);
        await FamilyPermissionOperations.AttachFamilyPermissionVisibilityAsync(db, familyUserId, connectionModel);
        await FamilySupportMessageOperations.AttachFamilyUsageAsync(db, familyUserId, connectionModel);

        var accepted = connectionModel.PermissionConnections.Where(item => item.IsAvailable).ToList();
        var now = DateTime.UtcNow;
        var nowOffset = DateTimeOffset.UtcNow;
        var subscriptionStatus = await GetSubscriptionStatusAsync(db, familyUserId, now);
        var wellness = new List<FamilyDashboardWellnessViewModel>();
        foreach (var connection in accepted)
        {
            var shared = await FamilyWellnessOperations.BuildAsync(db, familyUserId, connection.ConnectionId, now);
            var summary = shared?.Summary;
            if (summary is null) continue;
            wellness.Add(new FamilyDashboardWellnessViewModel
            {
                ConnectionId = connection.ConnectionId,
                PersonalDisplayName = summary.PersonalDisplayName,
                MoodStatus = summary.Mood.Status,
                MoodCounts = summary.Mood.MoodCounts,
                ActivityStatus = summary.Activity.Status,
                ActivityTotalCount = summary.Activity.TotalCount,
                ActivityCompletedCount = summary.Activity.CompletedCount
            });
        }

        var pending = await db.FamilyConnections.AsNoTracking()
            .Where(item => item.FamilyUserId == familyUserId && item.IsActive &&
                           item.ConnectionStatus == "Pending" &&
                           item.PersonalUser.AccountStatus == "Active" &&
                           item.PersonalUser.Role.RoleName == "Personal User")
            .Select(item => new
            {
                item.ConnectionId,
                item.RequestedByUserId,
                DisplayName = item.RequestedByUserId == familyUserId ? null : item.PersonalUser.DisplayName
            })
            .ToListAsync();
        var incoming = pending.Where(item => item.RequestedByUserId != familyUserId)
            .Select(item => new FamilyDashboardInvitationViewModel
            {
                ConnectionId = item.ConnectionId,
                DisplayName = item.DisplayName ?? string.Empty,
                Status = "Pending"
            }).ToList();
        var outgoing = pending.Where(item => item.RequestedByUserId == familyUserId)
            .Select(item => new FamilyDashboardInvitationViewModel
            {
                ConnectionId = item.ConnectionId,
                // Do not reveal the recipient's identity before they accept.
                DisplayName = "Request sent",
                Status = "Pending"
            }).ToList();

        var supportUsage = accepted
            .Where(connection => connection.Permissions.Any(permission =>
                permission.Code == "SupportMessages" && permission.IsEnabled))
            .Select(connection =>
            {
                var remaining = Math.Clamp(connection.SupportMessagesRemainingToday, 0,
                    FamilySupportMessageOperations.DailyLimit);
                return new FamilyDashboardSupportUsageViewModel
                {
                    ConnectionId = connection.ConnectionId,
                    PersonalDisplayName = connection.OtherUserName,
                    RemainingToday = remaining,
                    SentToday = FamilySupportMessageOperations.DailyLimit - remaining
                };
            }).ToList();

        var consultationRows = await ConsultationOperations.RowsAsync(db, familyUserId, "Family Member");
        var upcomingSessions = await db.TherapistSessions.AsNoTracking()
            .Where(session => session.SessionStatus == "Scheduled" && session.SessionStartAt > nowOffset &&
                              session.ConsultationRequest.RequesterUserId == familyUserId &&
                              (session.ConsultationRequest.PersonalUserId == null ||
                               session.ConsultationRequest.PersonalUserId == familyUserId))
            .OrderBy(session => session.SessionStartAt)
            .Take(10)
            .Select(session => new FamilyDashboardSessionViewModel
            {
                SessionId = session.TherapistSessionId,
                SessionStartAt = session.SessionStartAt,
                SessionEndAt = session.SessionEndAt,
                SessionStatus = session.SessionStatus
            }).ToListAsync();

        var sharedDataConnections = wellness.Count(item => item.MoodStatus == "Available" || item.ActivityStatus == "Available");
        var hasSummaryConsent = accepted.Any(connection => connection.Permissions.Any(permission =>
            (permission.Code is "MoodSummary" or "ActivitySummary") && permission.IsEnabled));
        var sharingStatus = sharedDataConnections > 0 ? "Shared data available"
            : accepted.Count == 0 ? "No accepted connections"
            : !hasSummaryConsent ? "Permission not granted"
            : subscriptionStatus is "Subscription required" or "Subscription expired" or "Verification unavailable"
                ? subscriptionStatus
                : "No wellness records available";

        return new FamilyDashboardViewModel
        {
            FamilyUserId = familyUserId,
            DisplayName = user.DisplayName,
            PreferredLanguage = user.UserProfile.PreferredLanguage is "ar" or "en"
                ? user.UserProfile.PreferredLanguage : "ar",
            OnboardingComplete = user.UserProfile.OnboardingCompletedAt is not null,
            SupportingRole = preference?.SupportingRole,
            Goals = goals,
            ConnectedLovedOnesCount = accepted.Count,
            IncomingRequestsCount = incoming.Count,
            OutgoingRequestsCount = outgoing.Count,
            SharedDataConnectionsCount = sharedDataConnections,
            SharingStatus = sharingStatus,
            SubscriptionStatus = subscriptionStatus,
            Notifications = await NotificationOperations.BuildListAsync(db, familyUserId, "Family Member"),
            IncomingInvitations = incoming,
            OutgoingInvitations = outgoing,
            SharedWellness = wellness,
            SupportUsage = supportUsage,
            ConsultationRequests = consultationRows.Select(r => new FamilyConsultationRequestItem
            {
                RequestId = r.Id, Topic = string.IsNullOrEmpty(r.Topic) ? "Consultation" : r.Topic,
                BeneficiaryName = r.Beneficiary, Status = r.Status, Format = r.Format,
                PreferredDateTimeJordan = r.Preferred?.ToOffset(TimeSpan.FromHours(3)).DateTime,
                CreatedAtUtc = r.CreatedAt, LatestConsentDecision = r.Consent,
                RequiresBeneficiaryConsent = r.RequiresBeneficiaryConsent
            }).ToList(),
            UpcomingSessions = upcomingSessions
        };
    }

    private static async Task<string> GetSubscriptionStatusAsync(NafasDbContext db, int familyUserId, DateTime nowUtc)
    {
        if (await FamilyPermissionOperations.HasActiveFamilySubscriptionAsync(db, familyUserId, nowUtc))
            return "Active";

        var latest = await db.Subscriptions.AsNoTracking()
            .Where(item => item.UserId == familyUserId && item.SubscriptionType == "Family")
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.SubscriptionId)
            .Select(item => new { item.SubscriptionStatus, item.IsCurrent, item.ValidFrom, item.ValidTo })
            .FirstOrDefaultAsync();
        if (latest is null) return "No subscription";
        if (latest.SubscriptionStatus == "Pending") return "Pending";
        if (latest.SubscriptionStatus == "Cancelled") return "Cancelled";
        if (latest.SubscriptionStatus == "Expired" ||
            (latest.SubscriptionStatus == "Active" && latest.ValidTo is not null && latest.ValidTo <= nowUtc))
            return "Subscription expired";
        if (latest.SubscriptionStatus == "Active" && latest.IsCurrent &&
            (latest.ValidFrom is null || latest.ValidFrom > nowUtc)) return "Pending";
        return latest.SubscriptionStatus == "Active" ? "Verification unavailable" : "No subscription";
    }
}
