using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

/// <summary>Reads and changes the five independent family permissions from their authoritative SQL history.</summary>
public static class FamilyPermissionOperations
{
    private sealed record PermissionDefinition(string Code, string Name, string Description, string? CategoryName)
    {
        public bool UsesSharingConsent => CategoryName is not null;
    }

    private sealed record HistoryValue(string Action, DateTime ChangedAtUtc, int EventId);

    private static readonly PermissionDefinition[] Definitions =
    [
        new("MoodSummary", "Mood Summary", "Allow this Family Member to access a mood summary when an eligible Family subscription is active.", "Mood Summary"),
        new("ActivitySummary", "Activity Summary", "Allow this Family Member to access an activity summary when an eligible Family subscription is active.", "Activity Summary"),
        new("SupportMessages", "Support Messages", "Allow the limited, predefined Family Support Messages feature. This does not enable open chat.", null),
        new("SafetyAlerts", "Safety Alerts", "Record permission for the future safety workflow. This does not authorize disclosure; Admin Safety Team review remains required.", null),
        new("ConsultationRequests", "Consultation Requests", "Allow future eligible Family consultation requests. Separate consent for each request will still be required.", null)
    ];

    public static async Task AttachPersonalPermissionsAsync(
        NafasDbContext db, int personalUserId, FamilyConnectionManagementViewModel model)
    {
        model.PermissionConnections = await BuildConnectionsAsync(db, personalUserId, "Personal User", personalView: true);
    }

    public static async Task AttachFamilyPermissionVisibilityAsync(
        NafasDbContext db, int familyUserId, FamilyConnectionManagementViewModel model)
    {
        model.PermissionConnections = await BuildConnectionsAsync(db, familyUserId, "Family Member", personalView: false);
    }

    public static async Task<FamilyPermissionChangeResult> ChangePermissionAsync(
        NafasDbContext db, int personalUserId, int connectionId, string permissionCode, bool enable)
    {
        var definition = Definitions.SingleOrDefault(item => item.Code == permissionCode);
        if (definition is null) return FamilyPermissionChangeResult.NotAllowed;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var personalUser = await db.Users.Include(user => user.Role)
                .SingleOrDefaultAsync(user => user.UserId == personalUserId && user.AccountStatus == "Active");
            if (personalUser?.Role.RoleName != "Personal User")
                return FamilyPermissionChangeResult.NotAllowed;

            // Hold an update lock until commit so a concurrent connection revocation cannot race this change.
            var connection = await db.FamilyConnections
                .FromSqlInterpolated($"SELECT * FROM dbo.FamilyConnections WITH (UPDLOCK, HOLDLOCK) WHERE ConnectionID = {connectionId}")
                .SingleOrDefaultAsync();
            if (connection is null || !connection.IsActive || connection.ConnectionStatus != "Accepted" ||
                connection.PersonalUserId != personalUserId)
                return FamilyPermissionChangeResult.NotAllowed;

            var familyUser = await db.Users.Include(user => user.Role)
                .SingleOrDefaultAsync(user => user.UserId == connection.FamilyUserId && user.AccountStatus == "Active");
            if (familyUser?.Role.RoleName != "Family Member")
                return FamilyPermissionChangeResult.NotAllowed;

            int? categoryId = null;
            if (definition.UsesSharingConsent)
            {
                categoryId = await db.SharingCategories.AsNoTracking()
                    .Where(category => category.CategoryName == definition.CategoryName)
                    .Select(category => (int?)category.SharingCategoryId)
                    .SingleOrDefaultAsync();
                if (categoryId is null) return FamilyPermissionChangeResult.NotAllowed;
            }

            var currentEnabled = await IsEnabledAsync(db, connectionId, definition, categoryId);
            if (currentEnabled == enable)
            {
                await transaction.CommitAsync();
                return FamilyPermissionChangeResult.Unchanged;
            }

            var now = DateTime.UtcNow;
            FamilySharingConsentHistory? consentEvent = null;
            if (definition.UsesSharingConsent)
            {
                consentEvent = new FamilySharingConsentHistory
                {
                    ConnectionId = connectionId,
                    SharingCategoryId = categoryId!.Value,
                    ConsentAction = enable ? "Enabled" : "Revoked",
                    ChangedByUserId = personalUserId,
                    ChangedAt = now
                };
                db.FamilySharingConsentHistories.Add(consentEvent);
            }
            else
            {
                var permissionEvent = new FamilyConnectionPermissionHistory
                {
                    ConnectionId = connectionId,
                    PermissionType = permissionCode,
                    PermissionAction = enable ? "Enabled" : "Revoked",
                    ChangedByUserId = personalUserId,
                    ChangedAt = now
                };
                db.FamilyConnectionPermissionHistories.Add(permissionEvent);
                await db.SaveChangesAsync();

                // This event has its own valid notification reference; it remains separate from summary-consent history.
                db.Notifications.Add(new Notification
                {
                    RecipientUserId = connection.FamilyUserId,
                    NotificationType = "PermissionChanged",
                    ResourceKey = "family.permission.changed",
                    PermissionEventId = permissionEvent.PermissionEventId,
                    CreatedAt = now
                });
            }

            await db.SaveChangesAsync();
            if (consentEvent is not null)
            {
                var resourceKey = (definition.Code, enable) switch
                {
                    ("MoodSummary", true) => "family.consent.mood-summary.granted",
                    ("MoodSummary", false) => "family.consent.mood-summary.revoked",
                    ("ActivitySummary", true) => "family.consent.activity-summary.granted",
                    ("ActivitySummary", false) => "family.consent.activity-summary.revoked",
                    _ => throw new InvalidOperationException("Unexpected family sharing consent type.")
                };
                db.Notifications.Add(new Notification
                {
                    RecipientUserId = connection.FamilyUserId,
                    NotificationType = "PermissionChanged",
                    ResourceKey = resourceKey,
                    FamilySharingConsentEventId = consentEvent.ConsentEventId,
                    CreatedAt = now
                });
                await db.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return FamilyPermissionChangeResult.Changed;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            await transaction.RollbackAsync();
            return FamilyPermissionChangeResult.NotAllowed;
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 1205 })
        {
            await transaction.RollbackAsync();
            return FamilyPermissionChangeResult.NotAllowed;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    /// <summary>Fail-closed check for future Family-protected data reads; this phase does not expose summary data.</summary>
    public static async Task<bool> CanAccessAsync(
        NafasDbContext db, int familyUserId, int connectionId, string permissionCode, DateTime? nowUtc = null)
    {
        var definition = Definitions.SingleOrDefault(item => item.Code == permissionCode);
        if (definition is null) return false;

        var familyUser = await db.Users.AsNoTracking().Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.UserId == familyUserId && user.AccountStatus == "Active");
        if (familyUser?.Role.RoleName != "Family Member") return false;

        var connection = await db.FamilyConnections.AsNoTracking()
            .Include(item => item.PersonalUser).ThenInclude(user => user.Role)
            .SingleOrDefaultAsync(item => item.ConnectionId == connectionId && item.FamilyUserId == familyUserId &&
                                          item.IsActive && item.ConnectionStatus == "Accepted");
        if (connection is null || connection.PersonalUser.AccountStatus != "Active" ||
            connection.PersonalUser.Role.RoleName != "Personal User") return false;

        int? categoryId = null;
        if (definition.UsesSharingConsent)
        {
            categoryId = await db.SharingCategories.AsNoTracking()
                .Where(category => category.CategoryName == definition.CategoryName)
                .Select(category => (int?)category.SharingCategoryId)
                .SingleOrDefaultAsync();
            if (categoryId is null) return false;
        }

        if (!await IsEnabledAsync(db, connectionId, definition, categoryId)) return false;
        // This phase has no alert-processing or consultation-submission endpoint. Their separate workflows must
        // add their own Admin review or request-specific consent check before any future protected operation.
        if (permissionCode is "SafetyAlerts" or "ConsultationRequests") return false;
        if (!definition.UsesSharingConsent) return true;

        var now = nowUtc ?? DateTime.UtcNow;
        return await HasActiveFamilySubscriptionAsync(db, familyUserId, now);
    }

    public static async Task<(bool IsEnabled, bool WasRevoked)> GetSummaryConsentAsync(
        NafasDbContext db, int connectionId, string permissionCode)
    {
        var definition = Definitions.SingleOrDefault(item => item.Code == permissionCode && item.UsesSharingConsent);
        if (definition is null) return (false, false);

        var categoryId = await db.SharingCategories.AsNoTracking()
            .Where(category => category.CategoryName == definition.CategoryName)
            .Select(category => (int?)category.SharingCategoryId)
            .SingleOrDefaultAsync();
        if (categoryId is null) return (false, false);

        var latest = await db.FamilySharingConsentHistories.AsNoTracking()
            .Where(item => item.ConnectionId == connectionId && item.SharingCategoryId == categoryId)
            .OrderByDescending(item => item.ChangedAt)
            .ThenByDescending(item => item.ConsentEventId)
            .Select(item => item.ConsentAction)
            .FirstOrDefaultAsync();
        return (latest == "Enabled", latest == "Revoked");
    }

    // No trusted subscription activation workflow is implemented yet. Keep paid access
    // closed until that workflow supplies verifiable activation records.
    private static IQueryable<Subscription> TrustedFamilySubscriptions(NafasDbContext db)
    {
        return PersonalFinanceOperations.TrustedSubscriptions(db,"Family",DateTime.UtcNow);
    }
    public static Task<bool> HasActiveFamilySubscriptionAsync(NafasDbContext db,int familyUserId,DateTime nowUtc) =>
        PersonalFinanceOperations.TrustedPaidAsync(db,familyUserId,"Family",nowUtc);
    public static Task<bool> HasExpiredFamilySubscriptionAsync(
        NafasDbContext db, int familyUserId, DateTime nowUtc)
    {
        return HasLatestExpiredFamilySubscriptionAsync(db, familyUserId, nowUtc);
    }

    private static async Task<bool> HasLatestExpiredFamilySubscriptionAsync(
        NafasDbContext db, int familyUserId, DateTime nowUtc)
    {
        var latest = await db.Subscriptions.AsNoTracking()
            .Where(subscription => subscription.UserId == familyUserId && subscription.SubscriptionType == "Family")
            .OrderByDescending(subscription => subscription.CreatedAt)
            .ThenByDescending(subscription => subscription.SubscriptionId)
            .Select(subscription => new { subscription.SubscriptionStatus, subscription.IsCurrent, subscription.ValidTo })
            .FirstOrDefaultAsync();
        return latest is not null && (latest.SubscriptionStatus == "Expired" ||
            (latest.SubscriptionStatus == "Active" && latest.IsCurrent && latest.ValidTo != null && latest.ValidTo <= nowUtc));
    }

    private static async Task<IReadOnlyList<FamilyPermissionConnectionViewModel>> BuildConnectionsAsync(
        NafasDbContext db, int currentUserId, string viewerRole, bool personalView)
    {
        var connections = await db.FamilyConnections.AsNoTracking()
            .Include(item => item.FamilyUser).ThenInclude(user => user.Role)
            .Include(item => item.PersonalUser).ThenInclude(user => user.Role)
            .Where(item => item.IsActive && item.ConnectionStatus == "Accepted" &&
                           (personalView ? item.PersonalUserId == currentUserId : item.FamilyUserId == currentUserId))
            .OrderByDescending(item => item.RequestedAt)
            .ToListAsync();

        var validConnections = connections.Where(item =>
            item.PersonalUser.AccountStatus == "Active" && item.PersonalUser.Role.RoleName == "Personal User" &&
            item.FamilyUser.AccountStatus == "Active" && item.FamilyUser.Role.RoleName == "Family Member" &&
            (viewerRole == "Personal User" ? item.PersonalUserId == currentUserId : item.FamilyUserId == currentUserId))
            .ToList();
        if (validConnections.Count == 0) return [];

        var ids = validConnections.Select(item => item.ConnectionId).ToArray();
        var categories = await db.SharingCategories.AsNoTracking()
            .Where(category => category.CategoryName == "Mood Summary" || category.CategoryName == "Activity Summary")
            .ToDictionaryAsync(category => category.CategoryName, category => category.SharingCategoryId);

        var history = new Dictionary<(int ConnectionId, string PermissionCode), List<HistoryValue>>();
        if (categories.Count > 0)
        {
            var sharingEvents = await db.FamilySharingConsentHistories.AsNoTracking()
                .Where(item => ids.Contains(item.ConnectionId) && categories.Values.Contains(item.SharingCategoryId))
                .Select(item => new { item.ConnectionId, item.SharingCategoryId, item.ConsentAction, item.ChangedAt, item.ConsentEventId })
                .ToListAsync();
            foreach (var item in sharingEvents)
            {
                var categoryName = categories.First(pair => pair.Value == item.SharingCategoryId).Key;
                var code = categoryName == "Mood Summary" ? "MoodSummary" : "ActivitySummary";
                AddHistory(history, (item.ConnectionId, code), new HistoryValue(item.ConsentAction, item.ChangedAt, item.ConsentEventId));
            }
        }

        var permissionEvents = await db.FamilyConnectionPermissionHistories.AsNoTracking()
            .Where(item => ids.Contains(item.ConnectionId) &&
                           (item.PermissionType == "SupportMessages" || item.PermissionType == "SafetyAlerts" || item.PermissionType == "ConsultationRequests"))
            .Select(item => new { item.ConnectionId, item.PermissionType, item.PermissionAction, item.ChangedAt, item.PermissionEventId })
            .ToListAsync();
        foreach (var item in permissionEvents)
            AddHistory(history, (item.ConnectionId, item.PermissionType), new HistoryValue(item.PermissionAction, item.ChangedAt, item.PermissionEventId));

        var now = DateTime.UtcNow;
        var familyIds = validConnections.Select(item => item.FamilyUserId).Distinct().ToArray();
        var eligibleSubscriptions = await PersonalFinanceOperations.TrustedSubscriptions(db,"Family",now).Where(s=>familyIds.Contains(s.UserId)).Select(s=>s.UserId).Distinct().ToListAsync();
        var subscriptionUsers = eligibleSubscriptions.ToHashSet();
        var familySubscriptionStates = await db.Subscriptions.AsNoTracking()
            .Where(subscription => familyIds.Contains(subscription.UserId) && subscription.SubscriptionType == "Family")
            .OrderByDescending(subscription => subscription.CreatedAt)
            .ThenByDescending(subscription => subscription.SubscriptionId)
            .Select(subscription => new { subscription.UserId, subscription.SubscriptionStatus, subscription.IsCurrent, subscription.ValidTo })
            .ToListAsync();
        var expiredUsers = familySubscriptionStates.GroupBy(subscription => subscription.UserId)
            .Where(group =>
            {
                var latest = group.First();
                return latest.SubscriptionStatus == "Expired" ||
                       (latest.SubscriptionStatus == "Active" && latest.IsCurrent && latest.ValidTo != null && latest.ValidTo <= now);
            })
            .Select(group => group.Key).ToHashSet();

        return validConnections.Select(connection =>
        {
            var otherUser = personalView ? connection.FamilyUser : connection.PersonalUser;
            var items = Definitions.Select(definition =>
            {
                var events = history.GetValueOrDefault((connection.ConnectionId, definition.Code)) ?? [];
                var latest = events.OrderByDescending(item => item.ChangedAtUtc).ThenByDescending(item => item.EventId).FirstOrDefault();
                var enabled = latest?.Action == "Enabled";
                var familyHasSubscription = subscriptionUsers.Contains(connection.FamilyUserId);
                var featureStatus = !enabled ? string.Empty
                    : definition.Code is "MoodSummary" or "ActivitySummary"
                        ? familyHasSubscription ? "Available" : expiredUsers.Contains(connection.FamilyUserId) ? "Subscription expired" : "Subscription required"
                        : definition.Code == "SupportMessages" ? "Available"
                        : definition.Code == "SafetyAlerts" ? "Admin Safety Team review required"
                        : definition.Code == "ConsultationRequests" ? "Specific request consent required; feature not yet available"
                        : "Feature not yet available";

                return new FamilyPermissionItemViewModel
                {
                    Code = definition.Code,
                    Name = definition.Name,
                    Description = definition.Description,
                    IsEnabled = enabled,
                    WasRevoked = latest?.Action == "Revoked",
                    PermissionStatus = enabled ? "Permission granted" : latest?.Action == "Revoked" ? "Permission revoked" : "Permission not granted",
                    FeatureStatus = featureStatus,
                    CanOpenSharedWellness = !personalView && enabled && familyHasSubscription &&
                                            (definition.Code is "MoodSummary" or "ActivitySummary"),
                    History = personalView
                        ? events.OrderByDescending(item => item.ChangedAtUtc).ThenByDescending(item => item.EventId)
                            .Select(item => new FamilyPermissionHistoryItemViewModel { Action = item.Action, ChangedAtUtc = item.ChangedAtUtc }).ToList()
                        : []
                };
            }).ToList();

            return new FamilyPermissionConnectionViewModel
            {
                ConnectionId = connection.ConnectionId,
                OtherUserName = otherUser.DisplayName,
                OtherUserEmail = otherUser.Email,
                IsAvailable = true,
                OtherUserId = otherUser.UserId,
                Permissions = items
            };
        }).ToList();
    }

    private static void AddHistory(
        Dictionary<(int ConnectionId, string PermissionCode), List<HistoryValue>> history,
        (int ConnectionId, string PermissionCode) key, HistoryValue value)
    {
        if (!history.TryGetValue(key, out var events))
        {
            events = [];
            history.Add(key, events);
        }
        events.Add(value);
    }

    private static async Task<bool> IsEnabledAsync(
        NafasDbContext db, int connectionId, PermissionDefinition definition, int? categoryId)
    {
        if (definition.UsesSharingConsent)
        {
        var latest = await db.FamilySharingConsentHistories.AsNoTracking()
                .Where(item => item.ConnectionId == connectionId && item.SharingCategoryId == categoryId)
                .OrderByDescending(item => item.ChangedAt)
                .ThenByDescending(item => item.ConsentEventId)
                .Select(item => item.ConsentAction)
                .FirstOrDefaultAsync();
            return latest == "Enabled";
        }

        var latestPermission = await db.FamilyConnectionPermissionHistories.AsNoTracking()
            .Where(item => item.ConnectionId == connectionId && item.PermissionType == definition.Code)
            .OrderByDescending(item => item.ChangedAt)
            .ThenByDescending(item => item.PermissionEventId)
            .Select(item => item.PermissionAction)
            .FirstOrDefaultAsync();
        return latestPermission == "Enabled";
    }
}

public enum FamilyPermissionChangeResult
{
    NotAllowed,
    Unchanged,
    Changed
}
