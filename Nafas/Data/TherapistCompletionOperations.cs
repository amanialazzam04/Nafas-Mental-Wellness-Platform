using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class TherapistCompletionOperations
{
    // Ending an existing authorized assignment is permitted by the current SQL trigger.
    public static async Task<bool> EndCareAsync(NafasDbContext db, int actor, string role, int assignmentId, string? reason)
    {
        reason = reason?.Trim();
        if (role is not ("Personal User" or "Therapist") || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var locked = await db.Database.SqlQuery<int>($"SELECT AssignmentID AS Value FROM dbo.TherapistAssignments WITH (UPDLOCK,HOLDLOCK) WHERE AssignmentID={assignmentId}").ToListAsync();
        if (locked.Count == 0) return false;
        var a = await db.TherapistAssignments.SingleOrDefaultAsync(x => x.AssignmentId == assignmentId &&
            x.Status == "Active" && x.EndedAt == null);
        if (a is null || (role == "Personal User" ? a.PersonalUserId != actor : a.TherapistUserId != actor) ||
            !await db.Users.AnyAsync(u => u.UserId == actor && u.AccountStatus == "Active" && u.Role.RoleName == role)) return false;
        var now = await Now(db);
        db.CareRelationshipAgreementHistory.Add(new CareRelationshipAgreement { SourceConsultationRequestId = a.SourceConsultationRequestId,
            PersonalUserId = a.PersonalUserId, TherapistUserId = a.TherapistUserId, ActorUserId = actor,
            Decision = "Withdrawn", Reason = reason, ChangedAt = now });
        a.Status = "Ended"; a.EndedAt = now; a.Reason = reason.Length <= 500 ? reason : reason[..500];
        var conversation = await db.TherapistConversations.SingleOrDefaultAsync(c => c.AssignmentId == assignmentId);
        if (conversation is not null && conversation.ClosedAt is null) conversation.ClosedAt = now;
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "care.ended", EntityType = "TherapistAssignment",
            EntityId = assignmentId.ToString(), OccurredAt = now });
        NotificationOperations.AddConsultationUpdate(db, actor == a.PersonalUserId ? a.TherapistUserId : a.PersonalUserId,
            a.SourceConsultationRequestId, now, "care.ended");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    private static Task<int> LockUser(NafasDbContext db, int id) =>
        db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id}").FirstOrDefaultAsync();
    private static Task<DateTime> Now(NafasDbContext db) =>
        db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
    private static Task<bool> ActivePersonal(NafasDbContext db, int id) =>
        db.Users.AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User");
    private static Task<bool> Assigned(NafasDbContext db, int therapist, int personal) =>
        db.TherapistAssignments.AnyAsync(a => a.TherapistUserId == therapist && a.PersonalUserId == personal &&
            a.Status == "Active" && a.EndedAt == null);

    public static async Task<bool> AgreeAsync(NafasDbContext db, int actor, string role, AgreementInput input)
    {
        var reason = input.Reason?.Trim();
        if (role is not ("Personal User" or "Therapist") || input.Decision is not ("Agreed" or "Rejected" or "Withdrawn") ||
            reason?.Length > 1000 || (input.Decision != "Agreed" && string.IsNullOrWhiteSpace(reason))) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var request = await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(r => r.ConsultationRequestId == input.RequestId &&
            r.RequestStatus == "Accepted" && r.PersonalUserId != null);
        if (request?.PersonalUserId is not int personal || (role == "Personal User" ? actor != personal : actor != request.TherapistUserId)) return false;
        await LockUser(db, request.TherapistUserId);
        await LockUser(db, personal);
        if (!await ActivePersonal(db, personal) ||
            (input.Decision != "Withdrawn" && await TherapistPricingOperations.ApprovedApplicationAsync(db, request.TherapistUserId) is null) ||
            !await db.Users.AnyAsync(u => u.UserId == actor && u.AccountStatus == "Active" && u.Role.RoleName == role)) return false;
        // For family requests the beneficiary's current consultation consent must still be valid.
        if (input.Decision == "Agreed" && (!await ConsultationOperations.CanProgressForCareAsync(db, request) ||
            await db.TherapistAssignments.AnyAsync(a => a.PersonalUserId == personal && a.Status == "Active" && a.EndedAt == null &&
                a.SourceConsultationRequestId != input.RequestId))) return false;
        var latest = await db.CareRelationshipAgreementHistory.Where(h => h.SourceConsultationRequestId == input.RequestId && h.ActorUserId == actor)
            .OrderByDescending(h => h.AgreementEventId).FirstOrDefaultAsync();
        if (latest?.Decision == input.Decision) return true;
        if (input.Decision == "Withdrawn" && latest?.Decision != "Agreed") return false;
        if (input.Decision == "Rejected" && latest?.Decision == "Agreed") return false;
        db.CareRelationshipAgreementHistory.Add(new CareRelationshipAgreement { SourceConsultationRequestId = input.RequestId,
            PersonalUserId = personal, TherapistUserId = request.TherapistUserId, ActorUserId = actor,
            Decision = input.Decision, Reason = reason, ChangedAt = await Now(db) });
        if (input.Decision == "Withdrawn")
        {
            var assignment = await db.TherapistAssignments.SingleOrDefaultAsync(a => a.SourceConsultationRequestId == input.RequestId &&
                a.Status == "Active" && a.EndedAt == null);
            if (assignment is not null)
            {
                var ended = await Now(db);
                assignment.Status = "Ended"; assignment.EndedAt = ended; assignment.Reason = reason!.Length <= 500 ? reason : reason[..500];
                var conversation = await db.TherapistConversations.SingleOrDefaultAsync(c => c.AssignmentId == assignment.AssignmentId);
                if (conversation is not null && conversation.ClosedAt is null) conversation.ClosedAt = ended;
                db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "care.ended", EntityType = "TherapistAssignment",
                    EntityId = assignment.AssignmentId.ToString(), OccurredAt = ended });
            }
        }
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "care.agreement." + input.Decision.ToLowerInvariant(),
            EntityType = "ConsultationRequest", EntityId = input.RequestId.ToString(), OccurredAt = await Now(db) });
        NotificationOperations.AddConsultationUpdate(db, actor == personal ? request.TherapistUserId : personal,
            request.ConsultationRequestId, await Now(db), "consultation.consent.updated");
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return true;
    }
    public static async Task<List<AgreementRow>> AgreementsAsync(NafasDbContext db, int actor, string role)
    {
        if (role is not ("Personal User" or "Therapist")) return [];
        if (role == "Therapist" ? await TherapistPricingOperations.ApprovedApplicationAsync(db, actor) is null : !await ActivePersonal(db, actor)) return [];
        var requests = await db.ConsultationRequests.AsNoTracking().Where(r => r.RequestStatus == "Accepted" &&
            r.PersonalUserId != null && (role == "Personal User" ? r.PersonalUserId == actor : r.TherapistUserId == actor))
            .ToListAsync();
        List<AgreementRow> result = [];
        foreach (var r in requests)
        {
            var events = db.CareRelationshipAgreementHistory.AsNoTracking().Where(h => h.SourceConsultationRequestId == r.ConsultationRequestId);
            if (!await ConsultationOperations.CanProgressForCareAsync(db, r) &&
                !await events.AnyAsync(h => h.ActorUserId == actor)) continue;
            var other = role == "Personal User" ? r.TherapistUserId : r.PersonalUserId!.Value;
            result.Add(new AgreementRow { RequestId = r.ConsultationRequestId,
                OwnDecision = await events.Where(h => h.ActorUserId == actor).OrderByDescending(h => h.AgreementEventId).Select(h => h.Decision).FirstOrDefaultAsync(),
                OtherDecision = await events.Where(h => h.ActorUserId == other).OrderByDescending(h => h.AgreementEventId).Select(h => h.Decision).FirstOrDefaultAsync() });
        }
        return result;
    }
    public static async Task<bool> AmendAsync(NafasDbContext db, int therapist, AmendmentInput input)
    {
        var text = input.NoteText?.Trim(); var reason = input.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 12000 || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LockUser(db, therapist);
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        var note = await db.ClinicalNotes.SingleOrDefaultAsync(n => n.ClinicalNoteId == input.ClinicalNoteId &&
            n.TherapistUserId == therapist && n.Status == "Finalized");
        if (note is null || !await Assigned(db, therapist, note.PersonalUserId) || !await ActivePersonal(db, note.PersonalUserId)) return false;
        var next = (await db.ClinicalNoteRevisions.Where(r => r.ClinicalNoteId == note.ClinicalNoteId)
            .Select(r => (int?)r.RevisionNumber).MaxAsync() ?? 0) + 1;
        var now = await Now(db);
        db.ClinicalNoteRevisions.Add(new ClinicalNoteRevision { ClinicalNoteId = note.ClinicalNoteId, RevisionNumber = next,
            AuthorTherapistUserId = therapist, NoteText = text, Reason = reason, CreatedAt = now });
        db.AuditLogs.Add(new AuditLog { ActorUserId = therapist, ActionCode = "clinical.note.amended",
            EntityType = "ClinicalNote", EntityId = note.ClinicalNoteId.ToString(), OccurredAt = now });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<List<ClinicalNoteRevision>> RevisionsAsync(NafasDbContext db, int therapist)
    {
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return [];
        return await db.ClinicalNoteRevisions.AsNoTracking().Where(r =>
            db.ClinicalNotes.Any(n => n.ClinicalNoteId == r.ClinicalNoteId && n.TherapistUserId == therapist &&
                db.TherapistAssignments.Any(a => a.TherapistUserId == therapist && a.PersonalUserId == n.PersonalUserId && a.Status == "Active" && a.EndedAt == null) &&
                db.Users.Any(u => u.UserId == n.PersonalUserId && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User")))
            .OrderBy(r => r.ClinicalNoteId).ThenBy(r => r.RevisionNumber).ToListAsync();
    }
    public static void History(NafasDbContext db, int participation, string? previous, string next, int? actor, DateTime now, string? systemCode = null)
    {
        db.GroupParticipationStatusHistory.Add(new GroupParticipationStatusHistory { ParticipationId = participation,
            PreviousStatus = previous, NewStatus = next, ActorUserId = actor, OperationCode = systemCode ?? (actor.HasValue ? "User" : "ExpirationReconciliation"), ChangedAt = now });
    }
    public static void GroupNotice(NafasDbContext db, int recipient, int group, int? participation, string key, DateTime now)
    {
        db.Notifications.Add(new Notification { RecipientUserId = recipient, GroupSessionId = group, ParticipationId = participation,
            NotificationType = participation.HasValue ? "GroupParticipation" : "GroupReview", ResourceKey = key, CreatedAt = now });
    }
    public static async Task<TherapistWorkspace?> WorkspaceAsync(NafasDbContext db, int id, DateTime? from = null, DateTime? until = null)
    {
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, id) is null) return null;
        var profile = await db.TherapistProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.TherapistUserId == id);
        var name = await db.Users.Where(u => u.UserId == id).Select(u => u.DisplayName).SingleAsync();
        var now = await Now(db);
        var requests = db.ConsultationRequests.AsNoTracking().Where(r => r.TherapistUserId == id);
        // Linked family requests may lose consent; exclude them from operational aggregates until revalidated.
        var visible = requests.Where(r => r.FamilyConnectionId == null || (r.PersonalUserId != null &&
            db.FamilyConnections.Any(c => c.ConnectionId == r.FamilyConnectionId && c.IsActive && c.ConnectionStatus == "Accepted" &&
                c.PersonalUserId == r.PersonalUserId && c.FamilyUserId == r.RequesterUserId &&
                c.PersonalUser.AccountStatus == "Active" && c.FamilyUser.AccountStatus == "Active") &&
            db.FamilyConnectionPermissionHistories.Where(h => h.ConnectionId == r.FamilyConnectionId && h.PermissionType == "ConsultationRequests")
              .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.PermissionEventId).Select(h => (int?)h.PermissionEventId).FirstOrDefault() == r.FamilyPermissionEventId &&
            db.ConsultationRequestConsentHistories.Where(h => h.ConsultationRequestId == r.ConsultationRequestId && h.PersonalUserId == r.PersonalUserId)
              .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.ConsentEventId).Select(h => h.ConsentDecision).FirstOrDefault() == "Approved"));
        var groups = db.GroupSessions.AsNoTracking().Where(g => g.TherapistUserId == id);
        var sessions = db.TherapistSessions.AsNoTracking().Where(s => s.ConsultationRequest.TherapistUserId == id &&
            visible.Any(r => r.ConsultationRequestId == s.ConsultationRequestId));
        if (from.HasValue) {
            visible = visible.Where(r => r.CreatedAt >= from.Value);
            sessions = sessions.Where(s => s.SessionStartAt >= from.Value);
            groups = groups.Where(g => g.StartsAt >= from.Value);
        }
        if (until.HasValue) {
            visible = visible.Where(r => r.CreatedAt < until.Value);
            sessions = sessions.Where(s => s.SessionStartAt < until.Value);
            groups = groups.Where(g => g.StartsAt < until.Value);
        }
        return new TherapistWorkspace { Name = name, Listed = profile?.IsDirectoryListed == true, Availability = profile?.AvailabilityStatus ?? "Unavailable",
            FromDate = from, ToDate = until?.AddDays(-1),
            Pending = await visible.CountAsync(r => r.RequestStatus == "Pending"), Accepted = await visible.CountAsync(r => r.RequestStatus == "Accepted"),
            Declined = await visible.CountAsync(r => r.RequestStatus == "Declined"),
            Withdrawn = await visible.CountAsync(r => r.RequestStatus == "Withdrawn"),
            Upcoming = await sessions.CountAsync(s => s.SessionStatus == "Scheduled" && s.SessionStartAt > now &&
                visible.Any(r => r.ConsultationRequestId == s.ConsultationRequestId)),
            Completed = await sessions.CountAsync(s => s.SessionStatus == "Completed" &&
                visible.Any(r => r.ConsultationRequestId == s.ConsultationRequestId)),
            Clients = await db.TherapistAssignments.CountAsync(a => a.TherapistUserId == id && a.Status == "Active" && a.EndedAt == null &&
                db.Users.Any(u => u.UserId == a.PersonalUserId && u.AccountStatus == "Active" && u.Role.RoleName == "Personal User")),
            FollowUps = await db.TherapistFollowUps.CountAsync(f => f.TherapistUserId == id && f.Status == "Assigned" &&
                (!from.HasValue || f.CreatedAt >= from.Value) && (!until.HasValue || f.CreatedAt < until.Value)),
            Groups = await groups.CountAsync(), PendingGroups = await groups.CountAsync(g => g.PublicationStatus == "Pending"),
            ParticipationRequests = await db.GroupSessionParticipations.CountAsync(p => p.Status == "Requested" && groups.Any(g => g.GroupSessionId == p.GroupSessionId)),
            Prices = (await TherapistPricingOperations.PricesAsync(db, id)).Where(p => p.IsEffective && p.ServiceType is "Individual" or "Family").ToList(),
            Agreements = await AgreementsAsync(db, id, "Therapist") };
    }
}

