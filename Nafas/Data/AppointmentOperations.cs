using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class AppointmentOperations
{
    private static Task<DateTime> Now(NafasDbContext db) =>
        db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();

    // All scheduling operations lock the therapist first, then the beneficiary.
    public static Task<int> LockUser(NafasDbContext db, int id) =>
        db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id}").FirstOrDefaultAsync();

    private static Task<bool> Role(NafasDbContext db, int id, string role) =>
        db.Users.AnyAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == role);

    private static async Task<bool> Run(NafasDbContext db, Func<Task<bool>> operation)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                if (!await operation()) return false;
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return true;
            }
            catch (Exception ex) when (attempt < 2 && IsDeadlock(ex))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(40 * (attempt + 1));
            }
        }
    }

    private static bool IsDeadlock(Exception ex) =>
        ex is SqlException { Number: 1205 } || ex.InnerException is not null && IsDeadlock(ex.InnerException);

    public static async Task<List<TherapistAvailabilityWindow>> WindowsAsync(NafasDbContext db, int therapist)
    {
        if (await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return [];
        return await db.TherapistAvailabilityWindows.AsNoTracking().Where(w => w.TherapistUserId == therapist)
            .OrderBy(w => w.StartsAt).ToListAsync();
    }

    public static async Task<bool> AddWindowAsync(NafasDbContext db, int therapist, DateTime? startLocal, DateTime? endLocal)
    {
        // Use the same Jordan conversion and second precision as consultation requests.
        var now = DateTimeOffset.UtcNow;
        var start = ConsultationOperations.PreferredTime(startLocal, now);
        var end = ConsultationOperations.PreferredTime(endLocal, now);
        if (start is null || end is null || end <= start) return false;
        return await Run(db, async () =>
        {
            if (await LockUser(db, therapist) == 0 || await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null ||
                await db.TherapistAvailabilityWindows.AnyAsync(w => w.TherapistUserId == therapist && w.StartsAt < end && w.EndsAt > start)) return false;
            db.TherapistAvailabilityWindows.Add(new TherapistAvailabilityWindow {
                TherapistUserId = therapist, StartsAt = start.Value, EndsAt = end.Value, CreatedAt = await Now(db) });
            return true;
        });
    }

    public static Task<bool> RemoveWindowAsync(NafasDbContext db, int therapist, int windowId) => Run(db, async () =>
    {
        if (await LockUser(db, therapist) == 0 || await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        var w = await db.TherapistAvailabilityWindows.SingleOrDefaultAsync(x => x.AvailabilityWindowId == windowId && x.TherapistUserId == therapist);
        if (w is null || await db.TherapistSessions.AnyAsync(s => s.ConsultationRequest.TherapistUserId == therapist &&
            s.SessionStatus == "Scheduled" && s.SessionStartAt < w.EndsAt && s.SessionEndAt > w.StartsAt)) return false;
        db.TherapistAvailabilityWindows.Remove(w);
        return true;
    });

    private static int Beneficiary(ConsultationRequest r) => r.PersonalUserId ?? r.RequesterUserId;

    private static async Task<ConsultationRequest?> LockedRequest(NafasDbContext db, int id)
    {
        var r = await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(x => x.ConsultationRequestId == id);
        if (r is null || await LockUser(db, r.TherapistUserId) == 0 || await LockUser(db, Beneficiary(r)) == 0) return null;
        await db.Database.SqlQuery<int>($"SELECT ConsultationRequestID AS Value FROM dbo.ConsultationRequests WITH (UPDLOCK,HOLDLOCK) WHERE ConsultationRequestID={id}").FirstOrDefaultAsync();
        r = await db.ConsultationRequests.AsNoTracking().SingleAsync(x => x.ConsultationRequestId == id);
        return r.RequestStatus == "Accepted" && await ConsultationOperations.CanProgressForCareAsync(db, r) ? r : null;
    }

    private static Task<AppointmentProposal?> Latest(NafasDbContext db, int requestId) =>
        db.AppointmentProposals.AsNoTracking().Where(p => p.ConsultationRequestId == requestId)
            .OrderByDescending(p => p.ProposalId).FirstOrDefaultAsync();

    private static Task<string?> Decision(NafasDbContext db, long proposalId, int actor) =>
        db.AppointmentDecisionHistories.Where(d => d.ProposalId == proposalId && d.ActorUserId == actor)
            .OrderByDescending(d => d.DecisionId).Select(d => d.Decision).FirstOrDefaultAsync();

    private static async Task<bool> Slot(NafasDbContext db, ConsultationRequest r, DateTimeOffset start, DateTimeOffset end)
    {
        if (r.DurationMinutesSnapshot is not > 0 || end - start != TimeSpan.FromMinutes(r.DurationMinutesSnapshot.Value) ||
            start <= DateTimeOffset.UtcNow) return false;
        if (!await db.TherapistAvailabilityWindows.AnyAsync(w => w.TherapistUserId == r.TherapistUserId &&
            w.StartsAt <= start && w.EndsAt >= end)) return false;
        int beneficiary = Beneficiary(r);
        return !await db.TherapistSessions.AnyAsync(s => s.SessionStatus == "Scheduled" && s.SessionStartAt < end && s.SessionEndAt > start &&
            (s.ConsultationRequest.TherapistUserId == r.TherapistUserId ||
             (s.ConsultationRequest.PersonalUserId ?? s.ConsultationRequest.RequesterUserId) == beneficiary));
    }

    private static Task<bool> HasSession(NafasDbContext db, int request) =>
        db.TherapistSessions.AnyAsync(s => s.ConsultationRequestId == request);

    // Used by both payment preparation and the simulator. Existing verified payments remain usable.
    public static async Task<bool> CanPreparePaymentAsync(NafasDbContext db, ConsultationRequest r)
    {
        var p = await Latest(db, r.ConsultationRequestId);
        return p is not null && await Decision(db, p.ProposalId, Beneficiary(r)) == "Approved" &&
            !await HasSession(db, r.ConsultationRequestId) && await Slot(db, r, p.StartsAt, p.EndsAt);
    }

    public static Task<bool> CompleteAsync(NafasDbContext db, int therapist, int requestId) => Run(db, async () =>
    {
        var r = await LockedRequest(db, requestId);
        if (r is null || r.TherapistUserId != therapist) return false;
        var session = await db.TherapistSessions.SingleOrDefaultAsync(s => s.ConsultationRequestId == requestId &&
            s.AppointmentProposalId != null && s.SessionStatus == "Scheduled");
        var now = await Now(db);
        if (session is null || session.SessionEndAt.UtcDateTime > now) return false;
        session.SessionStatus = "Completed";
        session.UpdatedAt = now;
        db.AuditLogs.Add(new AuditLog { ActorUserId = therapist, ActionCode = "appointment.completed",
            EntityType = "ConsultationRequest", EntityId = requestId.ToString(), OccurredAt = now });
        return true;
    });

    public static Task<bool> ProposeAsync(NafasDbContext db, int therapist, int requestId, DateTime? localStart) => Run(db, async () =>
    {
        var r = await LockedRequest(db, requestId);
        var start = ConsultationOperations.PreferredTime(localStart, DateTimeOffset.UtcNow);
        if (r is null || r.TherapistUserId != therapist || start is null || r.DurationMinutesSnapshot is not > 0 ||
            await HasSession(db, requestId)) return false;
        var end = start.Value.AddMinutes(r.DurationMinutesSnapshot.Value);
        if (!await Slot(db, r, start.Value, end)) return false;
        var latest = await Latest(db, requestId);
        if (latest?.StartsAt == start && latest.EndsAt == end) return true;
        db.AppointmentProposals.Add(new AppointmentProposal { ConsultationRequestId = requestId, TherapistUserId = therapist,
            StartsAt = start.Value, EndsAt = end, CreatedAt = await Now(db) });
        NotificationOperations.AddConsultationUpdate(db, Beneficiary(r), requestId, await Now(db), "appointment.proposed");
        return true;
    });

    public static Task<bool> DecideAsync(NafasDbContext db, int actor, int requestId, long proposalId, string decision) => Run(db, async () =>
    {
        if (decision is not ("Approved" or "Rejected" or "Withdrawn")) return false;
        var r = await LockedRequest(db, requestId);
        if (r is null || Beneficiary(r) != actor || await HasSession(db, requestId)) return false;
        var p = await Latest(db, requestId);
        if (p is null || p.ProposalId != proposalId || !await Slot(db, r, p.StartsAt, p.EndsAt)) return false;
        var previous = await Decision(db, proposalId, actor);
        if (previous == decision) return true;
        if (decision == "Withdrawn" && previous != "Approved") return false;
        db.AppointmentDecisionHistories.Add(new AppointmentDecisionHistory { ProposalId = proposalId, ActorUserId = actor,
            Decision = decision, ChangedAt = await Now(db) });
        NotificationOperations.AddConsultationUpdate(db, r.TherapistUserId, requestId, await Now(db), "appointment.decision");
        return true;
    });

    // No real-provider path exists. The simulator must have recorded its own server audit event.
    private static Task<bool> VerifiedDemo(NafasDbContext db, ConsultationRequest r, bool demoEnabled)
    {
        if (!demoEnabled || !DemoPaymentOperations.IsDemoDatabase(db)) return Task.FromResult(false);
        return db.Payments.AnyAsync(p => p.ConsultationRequestId == r.ConsultationRequestId && p.PayingUserId == r.RequesterUserId &&
            p.Status == "Verified" && p.VerifiedAt != null && p.ProviderReference != null && p.ProviderReference.StartsWith("DEMO-") &&
            p.Amount == r.PriceAmountSnapshot && p.Currency == r.PriceCurrencySnapshot &&
            db.AuditLogs.Any(a => a.EntityType == "Payment" && a.EntityId == p.PaymentId.ToString() &&
                a.ActorUserId == p.PayingUserId && a.ActionCode == "payment.demo.verified") &&
            !db.Refunds.Any(f => f.PaymentId == p.PaymentId && (f.Status == "Pending" || f.Status == "Approved" || f.Status == "Completed")));
    }

    public static Task<bool> ConfirmAsync(NafasDbContext db, int actor, int requestId, long proposalId, bool demoEnabled) => Run(db, async () =>
    {
        var r = await LockedRequest(db, requestId);
        if (r is null || (actor != Beneficiary(r) && actor != r.TherapistUserId && actor != r.RequesterUserId) ||
            await HasSession(db, requestId)) return false;
        var p = await Latest(db, requestId);
        if (p is null || p.ProposalId != proposalId || await Decision(db, proposalId, Beneficiary(r)) != "Approved" ||
            !await Slot(db, r, p.StartsAt, p.EndsAt) || !await VerifiedDemo(db, r, demoEnabled)) return false;
        db.TherapistSessions.Add(new TherapistSession { ConsultationRequestId = requestId, AppointmentProposalId = proposalId,
            SessionStartAt = p.StartsAt, SessionEndAt = p.EndsAt, SessionStatus = "Scheduled", CreatedAt = await Now(db) });
        foreach (var recipient in new[] { r.TherapistUserId, r.RequesterUserId, Beneficiary(r) }.Distinct())
            NotificationOperations.AddConsultationUpdate(db, recipient, requestId, await Now(db), "appointment.confirmed");
        return true;
    });

    public static Task<bool> ActivateCareAsync(NafasDbContext db, int actor, int requestId) => Run(db, async () =>
    {
        var r = await LockedRequest(db, requestId);
        if (r?.PersonalUserId is not int personal || (actor != personal && actor != r.TherapistUserId) ||
            !await db.TherapistSessions.AnyAsync(s => s.ConsultationRequestId == requestId && s.AppointmentProposalId != null && s.SessionStatus == "Scheduled") ||
            await db.TherapistAssignments.AnyAsync(a => a.PersonalUserId == personal && a.Status == "Active")) return false;
        foreach (var party in new[] { personal, r.TherapistUserId })
        {
            var decision = await db.CareRelationshipAgreementHistory.Where(h => h.SourceConsultationRequestId == requestId && h.ActorUserId == party)
                .OrderByDescending(h => h.AgreementEventId).Select(h => h.Decision).FirstOrDefaultAsync();
            if (decision != "Agreed") return false;
        }
        db.TherapistAssignments.Add(new TherapistAssignment { PersonalUserId = personal, TherapistUserId = r.TherapistUserId,
            SourceConsultationRequestId = requestId, Status = "Active", AssignedAt = await Now(db) });
        foreach (var recipient in new[] { personal, r.TherapistUserId })
            NotificationOperations.AddConsultationUpdate(db, recipient, requestId, await Now(db), "care.activated");
        return true;
    });

    public static async Task<AppointmentPage?> PageAsync(NafasDbContext db, int actor, int requestId)
    {
        var r = await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(x => x.ConsultationRequestId == requestId);
        if (r is null || (actor != Beneficiary(r) && actor != r.RequesterUserId && actor != r.TherapistUserId) ||
            !await ConsultationOperations.CanProgressForCareAsync(db, r)) return null;
        var p = await Latest(db, requestId);
        var session = await db.TherapistSessions.AsNoTracking().SingleOrDefaultAsync(s => s.ConsultationRequestId == requestId);
        var readyForPayment = p is not null && session is null && await CanPreparePaymentAsync(db, r);
        var paymentVerified = readyForPayment && await VerifiedDemo(db, r, true);
        long? cancelPayment = null;
        if (actor == r.TherapistUserId && DemoPaymentOperations.IsDemoDatabase(db) &&
            session?.AppointmentProposalId != null && session.SessionStatus == "Scheduled" && session.SessionStartAt > DateTimeOffset.UtcNow)
            cancelPayment = await db.Payments.Where(p => p.ConsultationRequestId == requestId && p.Status == "Verified" &&
                p.ProviderReference != null && p.ProviderReference.StartsWith("DEMO-"))
                .Select(p => (long?)p.PaymentId).FirstOrDefaultAsync();
        return new AppointmentPage { RequestId = requestId, Therapist = actor == r.TherapistUserId,
            RequestStatus = r.RequestStatus, Preferred = r.PreferredDateTime,
            PriceAmount = r.PriceAmountSnapshot, PriceCurrency = r.PriceCurrencySnapshot,
            DurationMinutes = r.DurationMinutesSnapshot,
            MediaSessionId = r.PreferredFormat=="Online" && session?.SessionStatus=="Scheduled" ? session.TherapistSessionId : null,
            Beneficiary = actor == Beneficiary(r), Requester = actor == r.RequesterUserId, Accepted = r.RequestStatus == "Accepted",
            CanPreparePayment = readyForPayment && !paymentVerified && actor == r.RequesterUserId,
            CanConfirm = readyForPayment && paymentVerified,
            ProposalId = p?.ProposalId, Start = p?.StartsAt, End = p?.EndsAt,
            Decision = p is null ? null : await Decision(db, p.ProposalId, Beneficiary(r)),
            SessionStatus = session?.SessionStatus, CurrentProposalId = session?.AppointmentProposalId, CancelPaymentId = cancelPayment,
            History = await (from h in db.TherapistSessionRescheduleHistories.AsNoTracking()
                join previous in db.AppointmentProposals on h.PreviousProposalId equals previous.ProposalId
                join replacement in db.AppointmentProposals on h.ReplacementProposalId equals replacement.ProposalId
                where session!=null && h.SessionId==session.TherapistSessionId orderby h.RescheduleId
                select new RescheduleDisplay(previous.StartsAt,replacement.StartsAt,h.ChangedAt)).ToListAsync() };
    }
}

public class AppointmentPage
{
    public string? RequestStatus { get; set; }
    public DateTimeOffset? Preferred { get; set; }
    public decimal? PriceAmount { get; set; }
    public string? PriceCurrency { get; set; }
    public int? DurationMinutes { get; set; }
    public int? MediaSessionId { get; set; }
    public List<RescheduleDisplay> History { get; set; } = [];
    public int RequestId { get; set; }
    public bool Therapist { get; set; }
    public bool Beneficiary { get; set; }
    public bool Requester { get; set; }
    public bool Accepted { get; set; }
    public bool CanPreparePayment { get; set; }
    public bool CanConfirm { get; set; }
    public long? ProposalId { get; set; }
    public DateTimeOffset? Start { get; set; }
    public DateTimeOffset? End { get; set; }
    public string? Decision { get; set; }
    public string? SessionStatus { get; set; }
    public long? CurrentProposalId { get; set; }
    public long? CancelPaymentId { get; set; }
}
public record RescheduleDisplay(DateTimeOffset PreviousStart, DateTimeOffset ReplacementStart, DateTime ChangedAt);

