using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;
using Nafas.Services.SafetyWorkflow;

namespace Nafas.Data;

public static class ClinicalSafetyGroupOperations
{
    public static Task<bool> PermissionAsync(NafasDbContext db, int id, string code) =>
        db.Users.AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == "Admin" &&
            u.AdminPermissionAssignmentAdminUsers.Any(p => p.RevokedAt == null && p.Permission.PermissionCode == code));

    private static Task<int> LockAsync(NafasDbContext db, int id) =>
        db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id}").FirstOrDefaultAsync();
    private static Task<int> LockGroupAsync(NafasDbContext db, int id) =>
        db.Database.SqlQuery<int>($"SELECT GroupSessionID AS Value FROM dbo.GroupSessions WITH (UPDLOCK,HOLDLOCK) WHERE GroupSessionID={id}").FirstOrDefaultAsync();
    private static Task<DateTime> NowAsync(NafasDbContext db) =>
        db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
    private static void Audit(NafasDbContext db, int actor, string action, string entity, int id, DateTime now) =>
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = action, EntityType = entity, EntityId = id.ToString(), OccurredAt = now });
    private static Task<bool> AssignedAsync(NafasDbContext db, int therapist, int personal) =>
        db.TherapistAssignments.AnyAsync(a => a.TherapistUserId == therapist && a.PersonalUserId == personal &&
            a.Status == "Active" && a.EndedAt == null &&
            db.Users.Any(u => u.UserId == personal && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User"));

    public static async Task<ClinicalPage?> ClinicalAsync(NafasDbContext db, int therapist)
    {
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return null;
        var clients = await db.Users.AsNoTracking().Where(u => u.AccountStatus == "Active" && u.Role.RoleName == "Personal User" &&
            db.TherapistAssignments.Any(a => a.TherapistUserId == therapist && a.PersonalUserId == u.UserId &&
                a.Status == "Active" && a.EndedAt == null)).Select(u => new CareClient { Id = u.UserId, Name = u.DisplayName }).ToListAsync();
        var ids = clients.Select(c => c.Id).ToList();
        var notes = await db.ClinicalNotes.AsNoTracking().Where(n => n.TherapistUserId == therapist && ids.Contains(n.PersonalUserId))
            .OrderByDescending(n => n.UpdatedAt).ThenByDescending(n => n.ClinicalNoteId).ToListAsync();
        return new ClinicalPage { Clients = clients, Notes = notes,
            Revisions = await TherapistCompletionOperations.RevisionsAsync(db, therapist) };
    }
    public static async Task<bool> SaveNoteAsync(NafasDbContext db, int therapist, ClinicalNoteInput input)
    {
        var text = input.NoteText?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 12000 || input.Action is not ("draft" or "finalize")) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(db, therapist);
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null ||
            !await AssignedAsync(db, therapist, input.PersonalUserId)) return false;
        if (input.TherapistSessionId is int session && !await db.TherapistSessions.AnyAsync(s => s.TherapistSessionId == session &&
            s.ConsultationRequest.TherapistUserId == therapist && s.ConsultationRequest.PersonalUserId == input.PersonalUserId)) return false;
        var now = await NowAsync(db);
        ClinicalNote note;
        if (input.ClinicalNoteId is int noteId)
        {
            var existing = await db.ClinicalNotes.SingleOrDefaultAsync(n => n.ClinicalNoteId == noteId &&
                n.TherapistUserId == therapist && n.PersonalUserId == input.PersonalUserId && n.Status == "Draft");
            if (existing is null || existing.TherapistSessionId != input.TherapistSessionId) return false;
            note = existing;
        }
        else
        {
            note = new ClinicalNote { TherapistUserId = therapist, PersonalUserId = input.PersonalUserId,
                TherapistSessionId = input.TherapistSessionId, CreatedAt = now };
            db.ClinicalNotes.Add(note);
        }
        note.NoteText = text;
        note.UpdatedAt = now;
        note.Status = input.Action == "finalize" ? "Finalized" : "Draft";
        await db.SaveChangesAsync();
        Audit(db, therapist, "clinical.note." + note.Status.ToLowerInvariant(), "ClinicalNote", note.ClinicalNoteId, now);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }
    public static async Task<SafetyPage?> SafetyAsync(NafasDbContext db, int admin)
    {
        var review = await PermissionAsync(db, admin, "safety.alerts.review");
        var assign = await PermissionAsync(db, admin, "safety.followup.assign");
        if (!review && !assign) return null;
        // Assignment alone does not reveal the safety queue or summaries.
        var alerts = review ? await db.SafetyAlerts.AsNoTracking().OrderByDescending(a => a.CreatedAt).ToListAsync() : [];
        var reviews = review ? await db.SafetyAlertReviews.AsNoTracking().OrderByDescending(r => r.ReviewedAt)
            .ThenByDescending(r => r.SafetyAlertReviewId).ToListAsync() : [];
        var followups = review ? await db.TherapistFollowUps.AsNoTracking().ToListAsync() : [];
        var therapists = new List<EligibleTherapist>();
        if (assign && review)
        {
            var users = await db.Users.AsNoTracking().Where(u => u.AccountStatus == "Active" && u.Role.RoleName == "Therapist")
                .Select(u => new { u.UserId, u.DisplayName }).ToListAsync();
            foreach (var u in users)
                if (await TherapistPricingOperations.ApprovedApplicationAsync(db, u.UserId) is not null) therapists.Add(new(u.UserId, u.DisplayName));
        }
        var alertKeys = alerts.Select(a => a.SafetyAlertId.ToString()).ToList();
        var reviewKeys = reviews.Select(r => r.SafetyAlertReviewId.ToString()).ToList();
        var followKeys = followups.Select(f => f.TherapistFollowUpId.ToString()).ToList();
        var audit = review ? await db.AuditLogs.AsNoTracking().Where(a => a.ActionCode.StartsWith("safety.") &&
            ((a.EntityType == "SafetyAlert" && alertKeys.Contains(a.EntityId!)) ||
             (a.EntityType == "SafetyAlertReview" && reviewKeys.Contains(a.EntityId!)) ||
             (a.EntityType == "TherapistFollowUp" && followKeys.Contains(a.EntityId!))))
            .OrderByDescending(a => a.OccurredAt).ThenByDescending(a => a.AuditLogId).ToListAsync() : [];
        return new SafetyPage { Alerts = alerts, Reviews = reviews, FollowUps = followups, Therapists = therapists, Audit = audit, CanReview = review, CanAssign = assign };
    }
    public static async Task<bool> ReviewSafetyAsync(NafasDbContext db, int admin, int alertId, string decision, string? reason)
    {
        reason = reason?.Trim();
        if (decision is not ("Reviewed" or "Closed") || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(db, admin);
        if (!await PermissionAsync(db, admin, "safety.alerts.review")) return false;
        var alert = await db.SafetyAlerts.SingleOrDefaultAsync(a => a.SafetyAlertId == alertId && a.Status != "Closed");
        if (alert is null) return false;
        if (decision == "Closed" && alert.Status != "InReview") return false;
        var now = await NowAsync(db);
        db.SafetyAlertReviews.Add(new SafetyAlertReview { SafetyAlertId = alertId, ReviewedByAdminUserId = admin,
            Decision = decision, ReviewNotes = reason, ReviewedAt = now });
        alert.Status = decision == "Closed" ? "Closed" : "InReview";
        alert.ClosedAt = decision == "Closed" ? now : null;
        Audit(db, admin, "safety.alert." + decision.ToLowerInvariant(), "SafetyAlert", alertId, now);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static Task<bool> AssignFollowUpAsync(NafasDbContext db, int admin, int alertId, int therapist, DateTime dueUtc, string? reason = null) =>
        SafetyWorkflowOperations.AssignTherapistAsync(db, admin, alertId, therapist, dueUtc, reason);

    public static async Task<List<FollowUpItem>?> FollowUpsAsync(NafasDbContext db, int therapist)
    {
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return null;
        return await (from f in SafetyWorkflowOperations.AuthorizedFollowUps(db, therapist).AsNoTracking()
                      join a in db.SafetyAlerts.AsNoTracking() on f.SafetyAlertId equals a.SafetyAlertId
                      where f.TherapistUserId == therapist
                      orderby f.DueAt
                      select new FollowUpItem(f, a.Summary)).ToListAsync();
    }
    public static async Task<bool> CompleteFollowUpAsync(NafasDbContext db, int therapist, int id, string? notes)
    {
        notes = notes?.Trim();
        if (string.IsNullOrWhiteSpace(notes) || notes.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(db, therapist);
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        var f = await SafetyWorkflowOperations.AuthorizedFollowUps(db, therapist).SingleOrDefaultAsync(x => x.TherapistFollowUpId == id &&
            x.TherapistUserId == therapist && x.Status == "Assigned");
        if (f is null) return false;
        var now = await NowAsync(db);
        f.Notes = notes; f.Status = "Completed"; f.CompletedAt = now;
        Audit(db, therapist, "safety.followup.completed", "TherapistFollowUp", id, now);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<bool> SubmitGroupAsync(NafasDbContext db, int therapist, GroupSessionInput input)
    {
        var title = input.Title?.Trim(); var description = input.Description?.Trim(); var topic = input.Topic?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 100 || string.IsNullOrWhiteSpace(description) || description.Length > 500 ||
            string.IsNullOrWhiteSpace(topic) || topic.Length > 100 || input.DurationMinutes is < 15 or > 180 ||
            input.Capacity is < 2 or > 30 || input.Price <= 0 || input.Price > 99999999.999m ||
            decimal.Round(input.Price, 3) != input.Price) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(db, therapist);
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        var now = await NowAsync(db);
        if (input.StartsAt.UtcDateTime <= now) return false;
        TherapistPriceProposal? proposal = null;
        if (!input.SaveDraft)
        {
            proposal = new TherapistPriceProposal { TherapistUserId = therapist, ServiceType = "Group", Amount = input.Price,
                Currency = "JOD", DurationMinutes = (short)input.DurationMinutes, SubmittedAt = now };
            db.TherapistPriceProposals.Add(proposal); await db.SaveChangesAsync();
        }
        var group = new GroupSession { TherapistUserId = therapist, Title = title, Description = description, Topic = topic,
            StartsAt = input.StartsAt.ToUniversalTime(), EndsAt = input.StartsAt.ToUniversalTime().AddMinutes(input.DurationMinutes),
            Capacity = input.Capacity, Price = input.Price, Currency = "JOD", PriceProposalId = proposal?.PriceProposalId,
            PublicationStatus = input.SaveDraft ? "Draft" : "Pending", AudioOnly = true, CameraRequired = false, CreatedAt = now };
        db.GroupSessions.Add(group); await db.SaveChangesAsync();
        Audit(db, therapist, input.SaveDraft ? "group.session.drafted" : "group.session.submitted", "GroupSession", group.GroupSessionId, now);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<bool> ReviewGroupAsync(NafasDbContext db, int admin, int groupId, string decision, string? reason)
    {
        reason = reason?.Trim();
        if (decision is not ("SessionApproved" or "PriceApproved" or "Rejected" or "NeedsChanges") || reason?.Length > 1000 ||
            (decision is "Rejected" or "NeedsChanges" && string.IsNullOrWhiteSpace(reason))) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(db, admin); await LockGroupAsync(db, groupId);
        var code = decision == "PriceApproved" ? "pricing.manage" : "sessions.consultations.manage";
        if (!await PermissionAsync(db, admin, code)) return false;
        var group = await db.GroupSessions.SingleOrDefaultAsync(g => g.GroupSessionId == groupId && g.PublicationStatus == "Pending");
        if (group is null || await TherapistPricingOperations.ApprovedApplicationAsync(db, group.TherapistUserId) is null ||
            await db.GroupSessionReviews.AnyAsync(r => r.GroupSessionId == groupId && r.Decision == decision)) return false;
        var now = await NowAsync(db);
        if (group.StartsAt.UtcDateTime <= now) return false;
        if (decision == "PriceApproved")
        {
            if (group.PriceProposalId is not int proposalId) return false;
            var proposal = await db.TherapistPriceProposals.AsNoTracking().SingleOrDefaultAsync(p => p.PriceProposalId == proposalId &&
                p.TherapistUserId == group.TherapistUserId && p.ServiceType == "Group" && p.Amount == group.Price && p.Currency == "JOD");
            if (proposal is null || await db.TherapistPriceReviewHistories.AnyAsync(r => r.PriceProposalId == proposalId)) return false;
            db.TherapistPriceReviewHistories.Add(new TherapistPriceReviewHistory { PriceProposalId = proposalId, Decision = "Approved",
                ReviewedByAdminUserId = admin, ReviewNotes = reason, ReviewedAt = now });
        }
        db.GroupSessionReviews.Add(new GroupSessionReview { GroupSessionId = groupId, Decision = decision,
            ReviewedByAdminUserId = admin, ReviewReason = reason, ReviewedAt = now });
        await db.SaveChangesAsync();
        if (decision is "Rejected" or "NeedsChanges") group.PublicationStatus = decision;
        else if (await db.GroupSessionReviews.AnyAsync(r => r.GroupSessionId == groupId && r.Decision == "SessionApproved") &&
                 await db.GroupSessionReviews.AnyAsync(r => r.GroupSessionId == groupId && r.Decision == "PriceApproved"))
            group.PublicationStatus = "Approved";
        if (group.PublicationStatus is "Approved" or "Rejected" or "NeedsChanges")
            TherapistCompletionOperations.GroupNotice(db, group.TherapistUserId, groupId, null, "group.review." + group.PublicationStatus.ToLowerInvariant(), now);
        Audit(db, admin, "group.review." + decision.ToLowerInvariant(), "GroupSession", groupId, now);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<bool> PaidEligibleAsync(NafasDbContext db, int personal)
    {
        if (!await PersonalWellnessOperations.ActiveAsync(db,personal)) return false;
        return await PersonalFinanceOperations.TrustedPaidAsync(db,personal,"Personal",DateTime.UtcNow);
    }
    public static async Task<GroupDirectoryPage> DirectoryAsync(NafasDbContext db, int personal)
    {
        var now = await NowAsync(db);
        var groups = await db.GroupSessions.AsNoTracking().Where(g => g.PublicationStatus == "Approved" && g.LifecycleStatus == "Open" && g.StartsAt > now)
            .OrderBy(g => g.StartsAt).ToListAsync();
        foreach (var group in groups)
            if (await db.GroupSessionParticipations.AnyAsync(p => p.GroupSessionId == group.GroupSessionId &&
                p.Status == "Reserved" && p.PaymentDeadline <= now))
                await ReconcileGroupAsync(db, group.GroupSessionId);
        var result = new GroupDirectoryPage { Eligible = await PaidEligibleAsync(db, personal) };
        foreach (var g in groups)
        {
            if (await TherapistPricingOperations.ApprovedApplicationAsync(db, g.TherapistUserId) is null ||
                g.PriceProposalId is not int proposal) continue;
            var review = await db.TherapistPriceReviewHistories.AsNoTracking().Where(r => r.PriceProposalId == proposal)
                .OrderByDescending(r => r.PriceReviewId).FirstOrDefaultAsync();
            if (review?.Decision != "Approved") continue;
            var name = await db.Users.Where(u => u.UserId == g.TherapistUserId).Select(u => u.DisplayName).SingleAsync();
            var rows = await db.GroupSessionParticipations.AsNoTracking().Where(p => p.GroupSessionId == g.GroupSessionId)
                .OrderByDescending(p => p.ParticipationId).ToListAsync();
            var paidIds = await db.Payments.Where(p => p.Status == "Verified" && p.VerifiedAt != null &&
                p.GroupParticipationId != null).Select(p => p.GroupParticipationId!.Value).ToListAsync();
            var used = rows.Count(p => p.Status == "Reserved" && (p.PaymentDeadline > now || paidIds.Contains(p.ParticipationId)));
            var mine = rows.FirstOrDefault(p => p.PersonalUserId == personal);
            result.Items.Add(new(g.GroupSessionId, g.Title, g.Topic, g.Description, name, g.StartsAt, g.EndsAt,
                g.Price, Math.Max(0, g.Capacity - used), mine?.Status, mine?.ParticipationId,
                mine != null && paidIds.Contains(mine.ParticipationId)));
        }
        return result;
    }
    public static async Task<bool> RequestGroupAsync(NafasDbContext db, int personal, int groupId, string? nickname)
    {
        nickname = nickname?.Trim();
        if (string.IsNullOrWhiteSpace(nickname) || nickname.Length > 24) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(db, personal); await LockGroupAsync(db, groupId);
        if (!await PaidEligibleAsync(db, personal)) return false;
        var group = await db.GroupSessions.SingleOrDefaultAsync(g => g.GroupSessionId == groupId && g.PublicationStatus == "Approved" && g.LifecycleStatus == "Open");
        var now = await NowAsync(db);
        if (group is null || group.StartsAt.UtcDateTime <= now ||
            await db.GroupSessionParticipations.AnyAsync(p => p.GroupSessionId == groupId && p.PersonalUserId == personal &&
                (p.Status == "Requested" || p.Status == "Waitlisted" || p.Status == "Reserved"))) return false;
        var participation = new GroupSessionParticipation { GroupSessionId = groupId, PersonalUserId = personal,
            Nickname = nickname, Status = "Requested", RequestedAt = now, CreatedAt = now };
        db.GroupSessionParticipations.Add(participation);
        await db.SaveChangesAsync();
        TherapistCompletionOperations.History(db, participation.ParticipationId, null, "Requested", personal, now);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    // All seat changes use the same locked session row. Reconciliation runs on requests, without a background worker.
    private static async Task ReconcileAsync(NafasDbContext db, GroupSession group, DateTime now)
    {
        var rows = await db.GroupSessionParticipations.Where(p => p.GroupSessionId == group.GroupSessionId)
            .OrderBy(p => p.RequestedAt).ThenBy(p => p.ParticipationId).ToListAsync();
        var paid = await db.Payments.Where(p => p.Status == "Verified" && p.VerifiedAt != null &&
            p.GroupParticipationId != null && db.GroupSessionParticipations.Any(g =>
                g.GroupSessionId == group.GroupSessionId && g.ParticipationId == p.GroupParticipationId))
            .Select(p => p.GroupParticipationId!.Value).ToListAsync();
        var expired = rows.Where(p => p.Status == "Reserved" && p.PaymentDeadline <= now && !paid.Contains(p.ParticipationId)).ToList();
        foreach (var p in expired)
        {
            p.Status = "Expired";
        }
        // The history trigger validates against the persisted participation state.
        await db.SaveChangesAsync();
        foreach (var p in expired)
        {
            TherapistCompletionOperations.History(db, p.ParticipationId, "Reserved", "Expired", null, now);
            var pendingPayments = await db.Payments.Where(x => x.GroupParticipationId == p.ParticipationId &&
                x.Status == "Pending").ToListAsync();
            foreach (var payment in pendingPayments)
            {
                payment.Status = "Cancelled";
                db.AuditLogs.Add(new AuditLog { ActorUserId = null, ActionCode = "payment.reservation.expired",
                    EntityType = "Payment", EntityId = payment.PaymentId.ToString(), OccurredAt = now });
            }
            TherapistCompletionOperations.GroupNotice(db, p.PersonalUserId, group.GroupSessionId, p.ParticipationId, "group.participation.expired", now);
        }
        // Persist expiration before inserting history so its SQL trigger sees the new state.
        await db.SaveChangesAsync();
        var used = rows.Count(p => p.Status == "Reserved");
        if (group.StartsAt.UtcDateTime <= now) return;
        foreach (var p in rows.Where(p => p.Status == "Waitlisted")
            .OrderBy(p => p.WaitlistPosition ?? int.MaxValue).ThenBy(p => p.RequestedAt).ThenBy(p => p.ParticipationId))
        {
            if (used >= group.Capacity) break;
            if (!await PaidEligibleAsync(db, p.PersonalUserId)) continue;
            p.Status = "Reserved"; p.PaymentDeadline = now.AddHours(2); p.WaitlistPosition = null; used++;
            await db.SaveChangesAsync();
            TherapistCompletionOperations.History(db, p.ParticipationId, "Waitlisted", "Reserved", null, now, "WaitlistPromotion");
            TherapistCompletionOperations.GroupNotice(db, p.PersonalUserId, group.GroupSessionId, p.ParticipationId, "group.participation.promoted", now);
        }
    }
    public static async Task ReconcileGroupAsync(NafasDbContext db, int groupId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockGroupAsync(db, groupId);
        var group = await db.GroupSessions.SingleOrDefaultAsync(g => g.GroupSessionId == groupId && g.PublicationStatus == "Approved" && g.LifecycleStatus == "Open");
        if (group is null) return;
        await ReconcileAsync(db, group, await NowAsync(db));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    public static async Task<bool> ReviewParticipationAsync(NafasDbContext db, int therapist, int groupId, int participationId, string decision)
    {
        if (decision is not ("Approve" or "Reject")) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockGroupAsync(db, groupId);
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        var group = await db.GroupSessions.SingleOrDefaultAsync(g => g.GroupSessionId == groupId &&
            g.TherapistUserId == therapist && g.PublicationStatus == "Approved" && g.LifecycleStatus == "Open");
        var row = await db.GroupSessionParticipations.SingleOrDefaultAsync(p => p.ParticipationId == participationId &&
            p.GroupSessionId == groupId && p.Status == "Requested");
        var now = await NowAsync(db);
        if (group is null || row is null || group.StartsAt.UtcDateTime <= now || !await PaidEligibleAsync(db, row.PersonalUserId)) return false;
        await ReconcileAsync(db, group, now);
        row.ReviewedByTherapistUserId = therapist; row.ReviewedAt = now;
        if (decision == "Reject") row.Status = "Rejected";
        else
        {
            var occupied = await db.GroupSessionParticipations.CountAsync(p => p.GroupSessionId == groupId && p.Status == "Reserved");
            // Include pending in-memory promotions made by reconciliation.
            db.ChangeTracker.DetectChanges();
            var tracked = db.ChangeTracker.Entries<GroupSessionParticipation>().Where(e => e.State == EntityState.Modified).ToList();
            foreach (var e in tracked)
            {
                if (e.OriginalValues[nameof(GroupSessionParticipation.Status)] as string == "Reserved") occupied--;
                if (e.Entity.Status == "Reserved") occupied++;
            }
            var waiting = await db.GroupSessionParticipations.Where(p => p.GroupSessionId == groupId && p.Status == "Waitlisted")
                .Select(p => (int?)p.WaitlistPosition).MaxAsync() ?? 0;
            if (occupied < group.Capacity) { row.Status = "Reserved"; row.PaymentDeadline = now.AddHours(2); }
            else { row.Status = "Waitlisted"; row.WaitlistPosition = waiting + 1; }
        }
        Audit(db, therapist, "group.participation.reviewed", "GroupSessionParticipation", participationId, now);
        await db.SaveChangesAsync();
        TherapistCompletionOperations.History(db, participationId, "Requested", row.Status, therapist, now);
        TherapistCompletionOperations.GroupNotice(db, row.PersonalUserId, groupId, participationId, "group.participation." + row.Status.ToLowerInvariant(), now);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<bool> CancelParticipationAsync(NafasDbContext db, int personal, int groupId, int participationId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockAsync(db, personal); await LockGroupAsync(db, groupId);
        if (!await db.Users.AnyAsync(u => u.UserId == personal && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User")) return false;
        var group = await db.GroupSessions.SingleOrDefaultAsync(g => g.GroupSessionId == groupId);
        var row = await db.GroupSessionParticipations.SingleOrDefaultAsync(p => p.ParticipationId == participationId &&
            p.GroupSessionId == groupId && p.PersonalUserId == personal && (p.Status == "Requested" || p.Status == "Waitlisted" || p.Status == "Reserved"));
        if (group is null || row is null || await db.Payments.AnyAsync(p =>
            p.GroupParticipationId == participationId && p.Status == "Verified")) return false;
        var now = await NowAsync(db);
        if (group.StartsAt.UtcDateTime <= now) return false;
        var previous = row.Status;
        row.Status = "Cancelled";
        await db.SaveChangesAsync();
        TherapistCompletionOperations.History(db, participationId, previous, "Cancelled", personal, now);
        TherapistCompletionOperations.GroupNotice(db, personal, groupId, participationId, "group.participation.cancelled", now);
        await ReconcileAsync(db, group, now);
        Audit(db, personal, "group.participation.cancelled", "GroupSessionParticipation", participationId, now);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
}


