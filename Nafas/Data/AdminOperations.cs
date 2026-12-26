using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class AdminOperations
{
    public static Task<bool> CanAsync(NafasDbContext db, int id, string code) =>
        db.Users.AsNoTracking().AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" &&
            u.Role.RoleName == "Admin" && u.AdminPermissionAssignmentAdminUsers.Any(a =>
                a.RevokedAt == null && a.Permission.PermissionCode == code));

    public static async Task<AdminMetricsPage> MetricsAsync(NafasDbContext db, int id, DateOnly? from, DateOnly? to)
    {
        var page = new AdminMetricsPage { From = from, To = to };
        if (!await CanAsync(db, id, "admin.access") && !await CanAsync(db, id, "reports.analytics.view")) return page;
        // Date filters apply to creation events; current-state counts are deliberately unfiltered.
        if (from.HasValue != to.HasValue || (from.HasValue && (to < from || to == DateOnly.MaxValue)))
        { page.Error = "Choose a valid date range."; return page; }
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        DateTime? start = from.HasValue ? TimeZoneInfo.ConvertTimeToUtc(from.Value.ToDateTime(TimeOnly.MinValue), zone) : null;
        DateTime? end = to.HasValue ? TimeZoneInfo.ConvertTimeToUtc(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), zone) : null;
        var users = db.Users.AsNoTracking().Where(u => (!start.HasValue || u.CreatedAt >= start) && (!end.HasValue || u.CreatedAt < end));
        var apps = db.TherapistApplications.AsNoTracking();
        var latest = db.TherapistApplicationStatusHistories.AsNoTracking().Where(h =>
            !db.TherapistApplicationStatusHistories.Any(other => other.ApplicationId == h.ApplicationId &&
                (other.ChangedAt > h.ChangedAt || (other.ChangedAt == h.ChangedAt &&
                 other.ApplicationStatusHistoryId > h.ApplicationStatusHistoryId))));
        bool analytics = await CanAsync(db, id, "reports.analytics.view");
        bool usersAllowed = analytics || await CanAsync(db, id, "admin.users.manage");
        bool therapistsAllowed = analytics || await CanAsync(db, id, "therapist.applications.review");
        bool sessionsAllowed = analytics || await CanAsync(db, id, "sessions.consultations.manage");
        bool familyAllowed = analytics || await CanAsync(db, id, "family.connections.manage");
        if (usersAllowed) page.Metrics.AddRange([
            new("Registered users (all time)", await db.Users.CountAsync()),
            new("Registrations in period", await users.CountAsync()),
            new("Personal registrations", await users.CountAsync(u => u.Role.RoleName == "Personal User")),
            new("Family registrations", await users.CountAsync(u => u.Role.RoleName == "Family Member")),
            new("Therapist registrations", await users.CountAsync(u => u.Role.RoleName == "Therapist")),
            new("Active accounts (current)", await db.Users.CountAsync(u => u.AccountStatus == "Active")),
            new("Suspended accounts (current)", await db.Users.CountAsync(u => u.AccountStatus == "Suspended"))
        ]);
        if (therapistsAllowed) page.Metrics.AddRange([
            new("Pending applications (current)", await latest.CountAsync(h => h.ApplicationStatus == "Pending")),
            new("Approved applications (current)", await latest.CountAsync(h => h.ApplicationStatus == "Approved")),
            new("Rejected applications (current)", await latest.CountAsync(h => h.ApplicationStatus == "Rejected"))
        ]);
        if (sessionsAllowed) page.Metrics.AddRange([
            new("Pending consultation requests (current)", await db.ConsultationRequests.CountAsync(r => r.RequestStatus == "Pending")),
            new("Scheduled sessions (current)", await db.TherapistSessions.CountAsync(s => s.SessionStatus == "Scheduled")),
            new("Upcoming sessions (current)", await db.TherapistSessions.CountAsync(s => s.SessionStatus == "Scheduled" && s.SessionStartAt >= DateTimeOffset.UtcNow)),
            new("Pending group proposals (current)", await db.GroupSessions.CountAsync(g => g.PublicationStatus == "Pending")),
            new("Active care relationships (current)", await db.TherapistAssignments.CountAsync(a => a.Status == "Active" && a.EndedAt == null)),
            new("Group sessions (all records)", await db.GroupSessions.CountAsync())
        ]);
        if (sessionsAllowed)
        {
            var requests = await db.ConsultationRequests.AsNoTracking().GroupBy(r => r.RequestStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
            foreach (var r in requests.Where(r => r.Status != "Pending"))
                page.Metrics.Add(new("Consultation: " + r.Status, r.Count));
            var sessions = await db.TherapistSessions.AsNoTracking().GroupBy(s => s.SessionStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
            foreach (var s in sessions.Where(s => s.Status != "Scheduled"))
                page.Metrics.Add(new("Session: " + s.Status, s.Count));
        }
        if (familyAllowed) page.Metrics.Add(new("Accepted family connections (current)",
            await db.FamilyConnections.CountAsync(c => c.ConnectionStatus == "Accepted" && c.IsActive)));
        if (analytics) page.Metrics.Add(new("Pending subscriptions (current)",
            await db.Subscriptions.CountAsync(s => s.SubscriptionStatus == "Pending")));
        if (analytics) page.Metrics.Add(new("Active subscriptions (current)",
            await db.Subscriptions.CountAsync(s => s.IsCurrent && s.SubscriptionStatus == "Active")));
        if (analytics)
        {
            var subscriptions = await db.Subscriptions.AsNoTracking().GroupBy(s => s.SubscriptionStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
            foreach (var s in subscriptions.Where(s => s.Status != "Pending"))
                page.Metrics.Add(new("Subscription: " + s.Status, s.Count));
        }
        page.HasFinance = await CanAsync(db, id, "finance.manage");
        if (page.HasFinance)
        {
            var verified = db.Payments.Where(p => p.Status == "Verified" && p.VerifiedAt != null &&
                p.ProviderReference != null && p.ProviderReference.Trim() != "" && p.Currency == "JOD" &&
                (!start.HasValue || p.VerifiedAt >= start) && (!end.HasValue || p.VerifiedAt < end));
            page.DemoVerifiedPayments = await verified.Where(p => p.ProviderReference!.StartsWith("DEMO-") &&
                db.AuditLogs.Any(a => a.EntityType == "Payment" && a.EntityId == p.PaymentId.ToString() &&
                    a.ActorUserId == p.PayingUserId && a.ActionCode == "payment.demo.verified")).SumAsync(p => (decimal?)p.Amount);
            // Official provider verification is not implemented. Do not classify arbitrary references as real revenue.
            page.VerifiedRevenue = null;
            page.SettledCommission = await db.TherapistSettlements.Where(s => s.Status == "Paid")
                .SumAsync(s => (decimal?)s.CommissionAmount) ?? 0m;
            page.SettledTherapistNet = await db.TherapistSettlements.Where(s => s.Status == "Paid")
                .SumAsync(s => (decimal?)s.NetAmount) ?? 0m;
        }
        // Dashboard trends use UTC calendar months and the same permission boundaries as the metrics.
        if (!from.HasValue && !to.HasValue)
        {
            var utc = DateTime.UtcNow;
            var first = new DateTime(utc.Year, utc.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
            var months = Enumerable.Range(0, 6).Select(i => first.AddMonths(i)).ToArray();
            void AddTrend(string label, IEnumerable<(int Year, int Month, decimal Value)> values)
            {
                var lookup = values.ToDictionary(v => (v.Year, v.Month), v => v.Value);
                page.Trends.Add(new(label, months.Select(m => new AdminTrendPoint(
                    m.ToString("yyyy-MM"), lookup.GetValueOrDefault((m.Year, m.Month)))).ToList()));
            }
            if (usersAllowed)
            {
                var rows = await db.Users.Where(u => u.CreatedAt >= first)
                    .GroupBy(u => new { u.CreatedAt.Year, u.CreatedAt.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync();
                AddTrend("User registrations", rows.Select(r => (r.Year, r.Month, (decimal)r.Count)));
            }
            if (sessionsAllowed)
            {
                var rows = await db.ConsultationRequests.Where(r => r.CreatedAt >= first)
                    .GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync();
                AddTrend("Consultation requests", rows.Select(r => (r.Year, r.Month, (decimal)r.Count)));
            }
            if (analytics)
            {
                var rows = await db.Subscriptions.Where(s => s.CreatedAt >= first)
                    .GroupBy(s => new { s.CreatedAt.Year, s.CreatedAt.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync();
                AddTrend("Subscription records", rows.Select(r => (r.Year, r.Month, (decimal)r.Count)));
            }
            if (page.HasFinance)
            {
                var rows = await db.Payments.Where(p => p.Status == "Verified" && p.VerifiedAt >= first &&
                    p.Currency == "JOD" && p.ProviderReference != null && p.ProviderReference.StartsWith("DEMO-") &&
                    db.AuditLogs.Any(a => a.EntityType == "Payment" && a.EntityId == p.PaymentId.ToString() &&
                        a.ActorUserId == p.PayingUserId && a.ActionCode == "payment.demo.verified"))
                    .GroupBy(p => new { p.VerifiedAt!.Value.Year, p.VerifiedAt.Value.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(p => p.Amount) }).ToListAsync();
                AddTrend("Verified demo payments (JOD)", rows.Select(r => (r.Year, r.Month, r.Total)));
            }
            if (await CanAsync(db, id, "auditlogs.review"))
                page.RecentActivity = await db.AuditLogs.AsNoTracking().OrderByDescending(a => a.OccurredAt)
                    .ThenByDescending(a => a.AuditLogId).Take(5)
                    .Select(a => new AdminActivity(a.ActionCode, a.OccurredAt)).ToListAsync();
        }
        if (await CanAsync(db, id, "safety.alerts.review"))
            page.Metrics.Add(new("Open safety alerts (current)", await db.SafetyAlerts.CountAsync(a => a.Status == "Open")));
        if(await CanAsync(db,id,"content.manage")) {
            page.Metrics.Add(new("Published content",await db.ManagedContents.CountAsync(c=>c.Status=="Published")));
            page.Metrics.Add(new("Draft content",await db.ManagedContents.CountAsync(c=>c.Status=="Draft")));
        }
        if(await CanAsync(db,id,"support.manage")) {
            page.Metrics.Add(new("Open tickets",await db.SupportTickets.CountAsync(c=>c.Status=="Open")));
            page.Metrics.Add(new("Resolved tickets",await db.SupportTickets.CountAsync(c=>c.Status=="Resolved")));
        }
        if(await CanAsync(db,id,"moderation.manage")) {
            page.Metrics.Add(new("Pending reports",await db.ModerationReports.CountAsync(c=>c.Status=="Pending")));
            page.Metrics.Add(new("Reviewed reports",await db.ModerationReports.CountAsync(c=>c.Status=="Resolved"||c.Status=="Dismissed")));
        }
        return page;
    }

    public static async Task<List<AdminConnectionRow>> ConnectionsAsync(NafasDbContext db, string? status)
    {
        var rows = await db.FamilyConnections.AsNoTracking()
            .Where(c => status == null || c.ConnectionStatus == status)
            .OrderByDescending(c => c.RequestedAt).ThenByDescending(c => c.ConnectionId).Take(200).ToListAsync();
        List<AdminConnectionRow> result = [];
        foreach (var c in rows)
        {
            async Task<string> Consent(string category) =>
                await db.FamilySharingConsentHistories.AsNoTracking()
                    .Where(h => h.ConnectionId == c.ConnectionId && h.SharingCategory.CategoryName == category)
                    .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.ConsentEventId)
                .Select(h => h.ConsentAction).FirstOrDefaultAsync() ?? "None";
            result.Add(new(c.ConnectionId, c.PersonalUserId, c.FamilyUserId, c.RequestedByUserId,
                c.ConnectionStatus, c.RequestedAt, c.EndedAt, await Consent("Mood Summary"), await Consent("Activity Summary")));
        }
        return result;
    }
}
