using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

/// <summary>Builds read-only, permission-filtered family wellness summaries from SQL data.</summary>
public static class FamilyWellnessOperations
{
    private static readonly string[] SharedMoodValues = ["Great", "Good", "Okay", "Low", "Anxious"];

    public static async Task<SharedWellnessViewModel?> BuildAsync(
        NafasDbContext db, int familyUserId, int? requestedConnectionId, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var familyUser = await db.Users
                .FromSqlInterpolated($"SELECT * FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserID = {familyUserId}")
                .Include(user => user.Role)
                .SingleOrDefaultAsync(user => user.AccountStatus == "Active");
            if (familyUser?.Role.RoleName != "Family Member") return null;

            var connections = await db.FamilyConnections.AsNoTracking()
                .Where(connection => connection.FamilyUserId == familyUserId && connection.IsActive &&
                                     connection.ConnectionStatus == "Accepted" &&
                                     connection.PersonalUser.AccountStatus == "Active" &&
                                     connection.PersonalUser.Role.RoleName == "Personal User")
                .OrderBy(connection => connection.PersonalUser.DisplayName)
                .Select(connection => new SharedWellnessConnectionOption
                {
                    ConnectionId = connection.ConnectionId,
                    PersonalDisplayName = connection.PersonalUser.DisplayName
                })
                .ToListAsync();

            if (connections.Count == 0)
            {
                await transaction.CommitAsync();
                return new SharedWellnessViewModel();
            }

            var selectedConnectionId = requestedConnectionId ?? connections[0].ConnectionId;
            if (!connections.Any(item => item.ConnectionId == selectedConnectionId)) return null;

            // The same lock is taken by consent and connection-revocation writes. It keeps the authorization
            // decision and summary projection in one transaction relative to those changes.
            var connection = await db.FamilyConnections
                .FromSqlInterpolated($"SELECT * FROM dbo.FamilyConnections WITH (UPDLOCK, HOLDLOCK) WHERE ConnectionID = {selectedConnectionId} AND FamilyUserID = {familyUserId}")
                .SingleOrDefaultAsync();
            if (connection is null || !connection.IsActive || connection.ConnectionStatus != "Accepted") return null;

            var personalUser = await db.Users
                .FromSqlInterpolated($"SELECT * FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE UserID = {connection.PersonalUserId}")
                .Include(user => user.Role)
                .SingleOrDefaultAsync(user => user.AccountStatus == "Active" && user.Role.RoleName == "Personal User");
            if (personalUser is null) return null;

            var summary = new SharedWellnessSummary
            {
                ConnectionId = connection.ConnectionId,
                PersonalDisplayName = personalUser.DisplayName,
                Mood = await BuildMoodSummaryAsync(db, familyUserId, connection, now),
                Activity = await BuildActivitySummaryAsync(db, familyUserId, connection, now)
            };

            await transaction.CommitAsync();
            return new SharedWellnessViewModel
            {
                Connections = connections,
                SelectedConnectionId = connection.ConnectionId,
                Summary = summary
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static async Task<SharedWellnessCategorySummary> BuildMoodSummaryAsync(
        NafasDbContext db, int familyUserId, FamilyConnection connection, DateTime now)
    {
        var permission = await FamilyPermissionOperations.GetSummaryConsentAsync(db, connection.ConnectionId, "MoodSummary");
        if (!permission.IsEnabled)
            return new SharedWellnessCategorySummary { Status = permission.WasRevoked ? "Permission revoked" : "Permission not granted" };

        var hasSubscription = await FamilyPermissionOperations.HasActiveFamilySubscriptionAsync(db, familyUserId, now);
        if (!hasSubscription)
            return new SharedWellnessCategorySummary
            {
                Status = await FamilyPermissionOperations.HasExpiredFamilySubscriptionAsync(db, familyUserId, now)
                    ? "Subscription expired" : "Subscription required"
            };

        if (!await FamilyPermissionOperations.CanAccessAsync(
                db, familyUserId, connection.ConnectionId, "MoodSummary", now))
            return new SharedWellnessCategorySummary { Status = "Permission revoked" };

        var counts = await CalculateMoodAsync(db, connection.PersonalUserId, now);
        return new SharedWellnessCategorySummary
        {
            Status = counts.Count == 0 ? "No wellness records available" : "Available",
            TotalCount = counts.Sum(item => item.Count),
            MoodCounts = counts.OrderBy(item => Array.IndexOf(SharedMoodValues, item.MoodValue)).ToList()
        };
    }

    private static async Task<SharedWellnessCategorySummary> BuildActivitySummaryAsync(
        NafasDbContext db, int familyUserId, FamilyConnection connection, DateTime now)
    {
        var permission = await FamilyPermissionOperations.GetSummaryConsentAsync(db, connection.ConnectionId, "ActivitySummary");
        if (!permission.IsEnabled)
            return new SharedWellnessCategorySummary { Status = permission.WasRevoked ? "Permission revoked" : "Permission not granted" };

        var hasSubscription = await FamilyPermissionOperations.HasActiveFamilySubscriptionAsync(db, familyUserId, now);
        if (!hasSubscription)
            return new SharedWellnessCategorySummary
            {
                Status = await FamilyPermissionOperations.HasExpiredFamilySubscriptionAsync(db, familyUserId, now)
                    ? "Subscription expired" : "Subscription required"
            };

        if (!await FamilyPermissionOperations.CanAccessAsync(
                db, familyUserId, connection.ConnectionId, "ActivitySummary", now))
            return new SharedWellnessCategorySummary { Status = "Permission revoked" };

        var activity = await CalculateActivityAsync(db, connection.PersonalUserId, now);
        var total = activity?.Total ?? 0;
        var completed = activity?.Completed ?? 0;
        return new SharedWellnessCategorySummary
        {
            Status = total == 0 ? "No wellness records available" : "Available",
            TotalCount = total,
            CompletedCount = completed,
            CompletionPercent = total == 0 ? 0 : Math.Round((decimal)completed * 100m / total, 1)
        };
    }

    // Internal calculations only. Public responses must pass the permission and subscription checks above.
    internal static async Task<List<SharedMoodCount>> CalculateMoodAsync(NafasDbContext db, int personalUserId, DateTime now)
    {
        var since = now.AddDays(-7);
        var counts = await db.MoodEntries.AsNoTracking()
            .Where(entry => entry.UserId == personalUserId &&
                            entry.RecordedAt >= since && entry.RecordedAt <= now &&
                            SharedMoodValues.Contains(entry.MoodValue))
            .GroupBy(entry => entry.MoodValue)
            .Select(group => new SharedMoodCount { MoodValue = group.Key, Count = group.Count() })
            .ToListAsync();
        return counts;
    }

    internal static async Task<PersonalActivityAggregate?> CalculateActivityAsync(NafasDbContext db, int personalUserId, DateTime now)
    {
        var since = now.AddDays(-7);
        var activity = await db.ActivityEntries.AsNoTracking()
            .Where(entry => entry.UserId == personalUserId &&
                            entry.RecordedAt >= since && entry.RecordedAt <= now)
            .GroupBy(_ => 1)
            .Select(group => new PersonalActivityAggregate
            {
                Total = group.Count(),
                Completed = group.Count(entry => entry.IsCompleted)
            })
            .SingleOrDefaultAsync();

        var total = activity?.Total ?? 0;
        var completed = activity?.Completed ?? 0;
        return activity;
    }
    internal sealed class PersonalActivityAggregate
    {
        public int Total { get; init; }
        public int Completed { get; init; }
    }}
