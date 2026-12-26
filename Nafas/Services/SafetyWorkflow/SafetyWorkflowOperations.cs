using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;
using Nafas.Services.AiDevelopment;

namespace Nafas.Services.SafetyWorkflow;

public static class SafetyWorkflowOperations
{
    private static void Audit(NafasDbContext db, int actor, string action, string entity, string id, DateTime now) =>
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = action, EntityType = entity, EntityId = id, OccurredAt = now });

    private static Task<int> LockUser(NafasDbContext db, int id, CancellationToken ct) =>
        db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id}").SingleOrDefaultAsync(ct);

    private static Task<int> LockAlert(NafasDbContext db, int id, CancellationToken ct) =>
        db.Database.SqlQuery<int>($"SELECT SafetyAlertID AS Value FROM dbo.SafetyAlerts WITH (UPDLOCK,HOLDLOCK) WHERE SafetyAlertID={id}").SingleOrDefaultAsync(ct);

    private static Task<bool> ActiveRole(NafasDbContext db, int id, string role, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == role, ct);

    public static async Task<int?> CreateSafetyAlertAsync(NafasDbContext db, int userId, Guid eventId,
        string source, string submittedText, bool acknowledged, CancellationToken ct = default)
    {
        if (!acknowledged || eventId == Guid.Empty || source is not ("PersonalSupport" or "JournalReflection") ||
            !SafetySignalPolicy.EligiblePersonalSignal(submittedText)) return null;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockUser(db, userId, ct);
        if (!await ActiveRole(db, userId, "Personal User", ct)) return null;
        var existing = await db.SafetyAlerts.AsNoTracking()
            .Where(a => a.PersonalUserId == userId && a.SourceEventId == eventId)
            .Select(a => (int?)a.SafetyAlertId).SingleOrDefaultAsync(ct);
        if (existing.HasValue) { await tx.CommitAsync(ct); return existing; }
        var now = DateTime.UtcNow;
        var alert = new SafetyAlert { PersonalUserId = userId, SourceEventId = eventId,
            AlertType = "SubmittedSafetySignal", Severity = "High", Source = source,
            Summary = "A submitted safety signal requires authorized human review.", Status = "Open", CreatedAt = now };
        db.SafetyAlerts.Add(alert);
        await db.SaveChangesAsync(ct);
        Audit(db, userId, "safety.alert.created", "SafetyAlert", alert.SafetyAlertId.ToString(), now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return alert.SafetyAlertId;
    }

    public static Task<bool> AssignedAsync(NafasDbContext db, int therapist, int personal, int assignment, CancellationToken ct) =>
        db.TherapistAssignments.AnyAsync(a => a.AssignmentId == assignment && a.TherapistUserId == therapist &&
            a.PersonalUserId == personal && a.Status == "Active" && a.EndedAt == null, ct);

    public static async Task<bool> CanReadFamilyNoticeAsync(NafasDbContext db, int recipient, int reviewId, CancellationToken ct = default)
    {
        return await VisibleFamilyNotices(db, recipient).AnyAsync(n => n.SafetyAlertReviewId == reviewId, ct);
    }

    // A single SQL predicate is used for lists, counts and direct reads.
    public static IQueryable<Notification> VisibleFamilyNotices(NafasDbContext db, int recipient) =>
        from n in db.Notifications.AsNoTracking()
        join r in db.SafetyAlertReviews.AsNoTracking() on n.SafetyAlertReviewId equals (int?)r.SafetyAlertReviewId
        join a in db.SafetyAlerts.AsNoTracking() on r.SafetyAlertId equals a.SafetyAlertId
        join p in db.FamilyConnectionPermissionHistories.AsNoTracking() on r.FamilyPermissionEventId equals (int?)p.PermissionEventId
        join c in db.FamilyConnections.AsNoTracking() on p.ConnectionId equals c.ConnectionId
        where n.RecipientUserId == recipient && r.EscalationRecipientUserId == recipient &&
              r.Decision == "Reviewed" && r.TherapistAssignmentId == null &&
              c.PersonalUserId == a.PersonalUserId && c.FamilyUserId == recipient &&
              c.IsActive && c.ConnectionStatus == "Accepted" &&
              p.PermissionType == "SafetyAlerts" && p.PermissionAction == "Enabled" &&
              p.ChangedByUserId == a.PersonalUserId &&
              p.PermissionEventId == db.FamilyConnectionPermissionHistories
                .Where(h => h.ConnectionId == c.ConnectionId && h.PermissionType == "SafetyAlerts")
                .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.PermissionEventId)
                .Select(h => h.PermissionEventId).FirstOrDefault() &&
              db.Users.Any(u => u.UserId == recipient && u.AccountStatus == "Active" && u.Role.RoleName == "Family Member") &&
              db.Users.Any(u => u.UserId == a.PersonalUserId && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User")
        select n;

    public sealed record FamilyCandidate(int ConnectionId, int RecipientId, string Name);

    public static async Task<List<FamilyCandidate>> EligibleFamilyRecipientsAsync(NafasDbContext db, int personal, CancellationToken ct)
    {
        var connections = await db.FamilyConnections.AsNoTracking().Where(c => c.PersonalUserId == personal &&
            c.IsActive && c.ConnectionStatus == "Accepted" && c.FamilyUser.AccountStatus == "Active" &&
            c.FamilyUser.Role.RoleName == "Family Member")
            .Select(c => new { c.ConnectionId, c.FamilyUserId, c.FamilyUser.DisplayName }).ToListAsync(ct);
        var result = new List<FamilyCandidate>();
        foreach (var c in connections)
        {
            var p = await db.FamilyConnectionPermissionHistories.AsNoTracking().Where(p =>
                p.ConnectionId == c.ConnectionId && p.PermissionType == "SafetyAlerts")
                .OrderByDescending(p => p.ChangedAt).ThenByDescending(p => p.PermissionEventId).FirstOrDefaultAsync(ct);
            if (p is { PermissionAction: "Enabled" } && p.ChangedByUserId == personal)
                result.Add(new(c.ConnectionId, c.FamilyUserId, c.DisplayName));
        }
        return result;
    }

    public static async Task<bool> AssignTherapistAsync(NafasDbContext db, int admin, int alertId,
        int therapist, DateTime due, string? reason, CancellationToken ct = default)
    {
        reason = reason?.Trim();
        if (due.Kind != DateTimeKind.Utc || due <= DateTime.UtcNow || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockUser(db, admin, ct);
        await LockUser(db, therapist, ct);
        if (!await ClinicalSafetyGroupOperations.PermissionAsync(db, admin, "admin.access") ||
            !await ClinicalSafetyGroupOperations.PermissionAsync(db, admin, "safety.alerts.review") ||
            !await ClinicalSafetyGroupOperations.PermissionAsync(db, admin, "safety.followup.assign") ||
            await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        if (await LockAlert(db, alertId, ct) == 0) return false;
        var alert = await db.SafetyAlerts.AsNoTracking().SingleAsync(a => a.SafetyAlertId == alertId, ct);
        if (alert.Status != "InReview" ||
            !await db.SafetyAlertReviews.AnyAsync(r => r.SafetyAlertId == alertId && r.Decision == "Reviewed", ct) ||
            await db.TherapistFollowUps.AnyAsync(f => f.SafetyAlertId == alertId, ct)) return false;
        var assignment = await db.TherapistAssignments.AsNoTracking().SingleOrDefaultAsync(a =>
            a.PersonalUserId == alert.PersonalUserId && a.TherapistUserId == therapist &&
            a.Status == "Active" && a.EndedAt == null, ct);
        if (assignment is null) return false;
        var now = DateTime.UtcNow;
        var review = new SafetyAlertReview { SafetyAlertId = alertId, ReviewedByAdminUserId = admin,
            Decision = "Reviewed", ReviewNotes = reason, ReviewedAt = now,
            EscalationRecipientUserId = therapist, TherapistAssignmentId = assignment.AssignmentId };
        db.SafetyAlertReviews.Add(review);
        await db.SaveChangesAsync(ct);
        var follow = new TherapistFollowUp { SafetyAlertId = alertId, TherapistUserId = therapist,
            AssignedByAdminUserId = admin, SafetyAlertReviewId = review.SafetyAlertReviewId,
            DueAt = due, CreatedAt = now, Status = "Assigned" };
        db.TherapistFollowUps.Add(follow);
        await db.SaveChangesAsync(ct);
        NotificationOperations.AddSafetyFollowUp(db, therapist, now);
        Audit(db, admin, "safety.followup.assigned", "TherapistFollowUp", follow.TherapistFollowUpId.ToString(), now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public static IQueryable<TherapistFollowUp> AuthorizedFollowUps(NafasDbContext db, int therapist) =>
        from f in db.TherapistFollowUps
        join r in db.SafetyAlertReviews on f.SafetyAlertReviewId equals (int?)r.SafetyAlertReviewId
        join a in db.SafetyAlerts on f.SafetyAlertId equals a.SafetyAlertId
        join care in db.TherapistAssignments on r.TherapistAssignmentId equals (int?)care.AssignmentId
        where f.TherapistUserId == therapist && r.SafetyAlertId == a.SafetyAlertId &&
            r.EscalationRecipientUserId == therapist && r.Decision == "Reviewed" &&
            r.FamilyPermissionEventId == null && care.TherapistUserId == therapist &&
            care.PersonalUserId == a.PersonalUserId && care.Status == "Active" && care.EndedAt == null &&
            db.Users.Any(u => u.UserId == a.PersonalUserId && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User")
        select f;

    public static async Task<bool> ReviewFamilyDisclosureAsync(NafasDbContext db, int admin, int alertId,
        int connectionId, int recipient, string? reason, bool harmReviewed, CancellationToken ct = default)
    {
        reason = reason?.Trim();
        if (!harmReviewed || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockUser(db, admin, ct);
        if (!await ClinicalSafetyGroupOperations.PermissionAsync(db, admin, "admin.access") ||
            !await ClinicalSafetyGroupOperations.PermissionAsync(db, admin, "safety.alerts.review") ||
            !await ClinicalSafetyGroupOperations.PermissionAsync(db, admin, "safety.family.escalate")) return false;
        if (await LockAlert(db, alertId, ct) == 0) return false;
        var alert = await db.SafetyAlerts.AsNoTracking().SingleAsync(a => a.SafetyAlertId == alertId, ct);
        if (alert.Status != "InReview" || !await db.SafetyAlertReviews.AnyAsync(r => r.SafetyAlertId == alertId && r.Decision == "Reviewed", ct)) return false;
        var connection = await db.FamilyConnections.FromSqlInterpolated(
            $"SELECT * FROM dbo.FamilyConnections WITH (UPDLOCK,HOLDLOCK) WHERE ConnectionID={connectionId}")
            .SingleOrDefaultAsync(ct);
        if (connection is null || !connection.IsActive || connection.ConnectionStatus != "Accepted" ||
            connection.PersonalUserId != alert.PersonalUserId || connection.FamilyUserId != recipient ||
            !await ActiveRole(db, recipient, "Family Member", ct) ||
            !await ActiveRole(db, alert.PersonalUserId, "Personal User", ct)) return false;
        var permission = await db.FamilyConnectionPermissionHistories.AsNoTracking()
            .Where(p => p.ConnectionId == connectionId && p.PermissionType == "SafetyAlerts")
            .OrderByDescending(p => p.ChangedAt).ThenByDescending(p => p.PermissionEventId).FirstOrDefaultAsync(ct);
        if (permission is null || permission.PermissionAction != "Enabled" || permission.ChangedByUserId != alert.PersonalUserId)
            return false;
        if (await db.SafetyAlertReviews.AnyAsync(r => r.SafetyAlertId == alertId &&
            r.EscalationRecipientUserId == recipient && r.FamilyPermissionEventId == permission.PermissionEventId, ct)) return false;
        var now = DateTime.UtcNow;
        var review = new SafetyAlertReview { SafetyAlertId = alertId, ReviewedByAdminUserId = admin,
            Decision = "Reviewed", ReviewNotes = reason, ReviewedAt = now, EscalationRecipientUserId = recipient,
            FamilyPermissionEventId = permission.PermissionEventId };
        db.SafetyAlertReviews.Add(review);
        await db.SaveChangesAsync(ct);
        db.Notifications.Add(new Notification { RecipientUserId = recipient, NotificationType = "GeneralSafety",
            ResourceKey = "safety.family.reviewed", SafetyAlertReviewId = review.SafetyAlertReviewId, CreatedAt = now });
        Audit(db, admin, "safety.family.disclosed", "SafetyAlertReview", review.SafetyAlertReviewId.ToString(), now);
        await db.SaveChangesAsync(ct);
        // Re-read the latest event under the same connection lock, shared with ChangePermissionAsync.
        var latest = await db.FamilyConnectionPermissionHistories.AsNoTracking()
            .Where(p => p.ConnectionId == connectionId && p.PermissionType == "SafetyAlerts")
            .OrderByDescending(p => p.ChangedAt).ThenByDescending(p => p.PermissionEventId)
            .Select(p => p.PermissionEventId).FirstAsync(ct);
        if (latest != permission.PermissionEventId) return false;
        await tx.CommitAsync(ct);
        return true;
    }
}
