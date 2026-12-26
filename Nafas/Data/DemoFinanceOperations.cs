using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

// All mutations here are limited to the explicitly configured demo environment by the controller.
public static class DemoFinanceOperations
{
    public static async Task<decimal> OutstandingAsync(NafasDbContext db, int therapist) =>
        await (from a in db.TherapistSettlementAdjustments
            join i in db.TherapistSettlementItems on a.OriginalSettlementItemId equals i.SettlementItemId
            join s in db.TherapistSettlements on i.SettlementId equals s.SettlementId
            where a.SettlementId==null && s.TherapistUserId==therapist
            select (decimal?)a.NetAdjustment).SumAsync() ?? 0m;
    // Finance must establish entitlement from the approved policy before recording
    // a late refund. There is no automatic refund for a completed service.
    public static async Task<bool> RecordLateRefundAsync(NafasDbContext db, int admin, long paymentId,
        decimal percentage, string? reason)
    {
        if (!DemoPaymentOperations.IsDemoDatabase(db) || percentage <= 0 || percentage > 100 ||
            decimal.Round(percentage, 2) != percentage || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await PersonalFinanceOperations.CanFinanceAsync(db, admin, "finance.manage")) return false;
        if (await db.Database.SqlQuery<long>($"SELECT PaymentID AS Value FROM dbo.Payments WITH(UPDLOCK,HOLDLOCK) WHERE PaymentID={paymentId}").FirstOrDefaultAsync() == 0) return false;
        var p = await db.Payments.SingleOrDefaultAsync(x=>x.PaymentId==paymentId && x.Status=="Verified" &&
            x.VerifiedAt!=null && x.ProviderReference!=null && x.ProviderReference.StartsWith("DEMO-"));
        if (p is null || !await db.AuditLogs.AnyAsync(a=>a.EntityType=="Payment" && a.EntityId==paymentId.ToString() &&
            a.ActorUserId==p.PayingUserId && a.ActionCode=="payment.demo.verified")) return false;
        bool settled = await (from i in db.TherapistSettlementItems join s in db.TherapistSettlements on i.SettlementId equals s.SettlementId
            where i.PaymentId==paymentId && s.Status=="Paid" select i).AnyAsync();
        bool postStartGroup = p.GroupParticipationId is int part && await (
            from gp in db.GroupSessionParticipations join g in db.GroupSessions on gp.GroupSessionId equals g.GroupSessionId
            join h in db.GroupSessionLifecycleHistories on g.GroupSessionId equals h.GroupSessionId
            where gp.ParticipationId==part && h.Decision=="Cancelled" && h.ChangedAt>=g.StartsAt select h).AnyAsync();
        var utcNow = await db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
        var lateIndividual = await LateIndividualPaymentIds(db,
            new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc))).ContainsAsync(paymentId);
        if (!settled && !postStartGroup && !lateIndividual) return false;
        if (await db.Refunds.AnyAsync(r=>r.PaymentId==paymentId && (r.Status=="Pending" || r.Status=="Approved"))) return false;
        decimal completed=await db.Refunds.Where(r=>r.PaymentId==paymentId && r.Status=="Completed").SumAsync(r=>(decimal?)r.Amount)??0m;
        decimal amount=Math.Round(p.Amount*percentage/100m,3,MidpointRounding.AwayFromZero);
        if(amount<=0 || completed+amount>p.Amount) return false;
        var now=DateTime.UtcNow;
        db.Refunds.Add(new(){PaymentId=paymentId,RequestedByUserId=admin,Amount=amount,Percentage=percentage,
            Reason=reason.Trim(),Status="Pending",CreatedAt=now});
        db.AuditLogs.Add(new(){ActorUserId=admin,ActionCode="refund.finance.entitlement-recorded",EntityType="Payment",EntityId=paymentId.ToString(),OccurredAt=now});
        await db.SaveChangesAsync();await tx.CommitAsync();return true;
    }
    public static decimal? RefundAmount(decimal original, TimeSpan remaining)
    {
        if (original <= 0 || remaining <= TimeSpan.Zero) return null;
        var amount = original * (remaining > TimeSpan.FromHours(24) ? 1m : 0.5m);
        return Math.Round(amount, 3, MidpointRounding.AwayFromZero);
    }

    // Only self-consultations are added to the existing manual finance workflow.
    // Family and group eligibility, and open settlement items, retain their rules.
    public static IQueryable<long> LateIndividualPaymentIds(NafasDbContext db, DateTimeOffset now) =>
        from p in db.Payments
        join r in db.ConsultationRequests on p.ConsultationRequestId equals (int?)r.ConsultationRequestId
        where p.GroupParticipationId == null && p.SubscriptionId == null &&
            r.FamilyConnectionId == null && r.RequesterUserId == p.PayingUserId &&
            (r.PersonalUserId == null || r.PersonalUserId == p.PayingUserId) &&
            db.Users.Any(u => u.UserId == p.PayingUserId && u.Role.RoleName == "Personal User") &&
            db.TherapistSessions.Any(s => s.ConsultationRequestId == r.ConsultationRequestId &&
                s.AppointmentProposalId != null && s.SessionStartAt <= now &&
                (s.SessionStatus == "Scheduled" || s.SessionStatus == "Completed")) &&
            !db.TherapistSettlementItems.Any(i => i.PaymentId == p.PaymentId)
        select p.PaymentId;

    public static bool CanReviewCancellation(decimal original, decimal amount, decimal percentage,
        TimeSpan remainingAtRequest, bool therapist, bool approve)
    {
        if (!approve || original <= 0 || remainingAtRequest <= TimeSpan.Zero) return false;
        decimal expectedPercentage = therapist || remainingAtRequest > TimeSpan.FromHours(24) ? 100 : 50;
        decimal? expectedAmount = therapist ? Math.Round(original, 3, MidpointRounding.AwayFromZero)
            : RefundAmount(original, remainingAtRequest);
        return amount == expectedAmount && percentage == expectedPercentage;
    }
    public static async Task<bool> RequestRefundAsync(NafasDbContext db, int actor, long paymentId, string? reason)
    {
        if (!DemoPaymentOperations.IsDemoDatabase(db) || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await TherapistPricingOperations.LockUserAsync(db, actor) == 0 ||
            !await db.Users.AnyAsync(u => u.UserId == actor && u.AccountStatus == "Active" &&
                (u.Role.RoleName == "Personal User" || u.Role.RoleName == "Family Member"))) return false;
        var payment = await db.Payments.SingleOrDefaultAsync(p => p.PaymentId == paymentId && p.PayingUserId == actor &&
            p.Status == "Verified" && p.ProviderReference != null && p.ProviderReference.StartsWith("DEMO-") && p.VerifiedAt != null &&
            db.AuditLogs.Any(a => a.EntityType == "Payment" && a.EntityId == p.PaymentId.ToString() &&
                a.ActorUserId == actor && a.ActionCode == "payment.demo.verified"));
        if (payment?.ConsultationRequestId is not int requestId ||
            await db.TherapistSettlementItems.AnyAsync(i => i.PaymentId == paymentId) ||
            await db.Refunds.AnyAsync(r => r.PaymentId == paymentId && r.Status != "Rejected")) return false;
        var request = await db.ConsultationRequests.SingleAsync(r => r.ConsultationRequestId == requestId);
        // A self-consultation may be cancelled by its payer/beneficiary. Linked-family
        // cancellation authority needs a separate decision.
        if (request.RequesterUserId != actor || request.FamilyConnectionId != null ||
            (request.PersonalUserId != null && request.PersonalUserId != actor)) return false;
        var session = await db.TherapistSessions.SingleOrDefaultAsync(s => s.ConsultationRequestId == requestId &&
            s.AppointmentProposalId != null && s.SessionStatus == "Scheduled");
        if (session is null) return false;
        var now = DateTime.UtcNow;
        var remaining = session.SessionStartAt.UtcDateTime - now;
        if (RefundAmount(payment.Amount, remaining) is not decimal amount) return false;
        decimal percentage = remaining > TimeSpan.FromHours(24) ? 100 : 50;
        db.Refunds.Add(new Refund { PaymentId = paymentId, RequestedByUserId = actor, Amount = amount,
            Percentage = percentage, Reason = reason.Trim(), Status = "Pending", CreatedAt = now });
        session.SessionStatus = "Cancelled"; session.UpdatedAt = now;
        db.Notifications.Add(new Notification { RecipientUserId = request.TherapistUserId, NotificationType = "ConsultationUpdate",
            ResourceKey = "consultation.appointment.cancelled", ConsultationRequestId = requestId, CreatedAt = now });
        db.Notifications.Add(new Notification { RecipientUserId = actor, NotificationType = "ConsultationUpdate",
            ResourceKey = "refund.demo.pending", ConsultationRequestId = requestId, CreatedAt = now });
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "refund.requested", EntityType = "Payment",
            EntityId = paymentId.ToString(), OccurredAt = now });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }

    public static async Task<bool> TherapistCancelAsync(NafasDbContext db, int therapist, long paymentId, string? reason)
    {
        if (!DemoPaymentOperations.IsDemoDatabase(db) || string.IsNullOrWhiteSpace(reason) || reason.Length > 1000) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await TherapistPricingOperations.LockUserAsync(db, therapist) == 0 ||
            await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        var p = await db.Payments.SingleOrDefaultAsync(x => x.PaymentId == paymentId && x.Status == "Verified" &&
            x.VerifiedAt != null && x.ProviderReference != null && x.ProviderReference.StartsWith("DEMO-") &&
            db.AuditLogs.Any(a => a.EntityType == "Payment" && a.EntityId == x.PaymentId.ToString() &&
                a.ActorUserId == x.PayingUserId && a.ActionCode == "payment.demo.verified"));
        if (p?.ConsultationRequestId is not int requestId ||
            await db.TherapistSettlementItems.AnyAsync(i => i.PaymentId == paymentId) ||
            await db.Refunds.AnyAsync(r => r.PaymentId == paymentId && r.Status != "Rejected")) return false;
        var request = await db.ConsultationRequests.SingleAsync(r => r.ConsultationRequestId == requestId);
        if (request.TherapistUserId != therapist) return false;
        var session = await db.TherapistSessions.SingleOrDefaultAsync(s => s.ConsultationRequestId == requestId &&
            s.AppointmentProposalId != null && s.SessionStatus == "Scheduled");
        var now = await db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
        if (session is null || session.SessionStartAt.UtcDateTime <= now) return false;
        session.SessionStatus = "Cancelled"; session.UpdatedAt = now;
        db.Refunds.Add(new Refund { PaymentId = paymentId, RequestedByUserId = therapist, Amount = p.Amount,
            Percentage = 100, Reason = reason.Trim(), Status = "Pending", CreatedAt = now });
        db.AuditLogs.Add(new AuditLog { ActorUserId = therapist, ActionCode = "refund.requested",
            EntityType = "Payment", EntityId = paymentId.ToString(), OccurredAt = now });
        foreach (var recipient in new[] { request.RequesterUserId, request.PersonalUserId ?? request.RequesterUserId }.Distinct())
        {
            db.Notifications.Add(new Notification { RecipientUserId = recipient, NotificationType = "ConsultationUpdate",
                ResourceKey = "consultation.appointment.cancelled", ConsultationRequestId = requestId, CreatedAt = now });
            if (recipient == p.PayingUserId)
                db.Notifications.Add(new Notification { RecipientUserId = recipient, NotificationType = "ConsultationUpdate",
                    ResourceKey = "refund.demo.pending", ConsultationRequestId = requestId, CreatedAt = now });
        }
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }

    public static async Task<bool> ReviewRefundAsync(NafasDbContext db, int admin, long refundId, bool approve)
    {
        if (!DemoPaymentOperations.IsDemoDatabase(db)) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await PersonalFinanceOperations.CanFinanceAsync(db, admin, "finance.manage")) return false;
        var refund = await db.Refunds.SingleOrDefaultAsync(r => r.RefundId == refundId && r.Status == "Pending");
        if (refund is null) return false;
        var payment = await db.Payments.SingleAsync(p => p.PaymentId == refund.PaymentId);
        if (payment.Status != "Verified" || payment.ProviderReference == null || !payment.ProviderReference.StartsWith("DEMO-") ||
            !await db.AuditLogs.AnyAsync(a => a.EntityType == "Payment" && a.EntityId == payment.PaymentId.ToString() &&
                a.ActorUserId == payment.PayingUserId && a.ActionCode == "payment.demo.verified") ||
            await db.Refunds.Where(r => r.PaymentId == payment.PaymentId && r.Status == "Completed")
                .SumAsync(r => (decimal?)r.Amount) + refund.Amount > payment.Amount) return false;
        if (payment.ConsultationRequestId is int consultationId)
        {
            var request = await db.ConsultationRequests.SingleAsync(r => r.ConsultationRequestId == consultationId);
            var session = await db.TherapistSessions.SingleOrDefaultAsync(s => s.ConsultationRequestId == consultationId &&
                s.AppointmentProposalId != null);
            bool therapist = refund.RequestedByUserId == request.TherapistUserId;
            bool payer = refund.RequestedByUserId == payment.PayingUserId &&
                request.RequesterUserId == payment.PayingUserId && request.FamilyConnectionId == null &&
                (request.PersonalUserId == null || request.PersonalUserId == payment.PayingUserId);
            if (therapist || payer)
            {
                bool cancellation = session?.SessionStatus == "Cancelled" ||
                    await db.AuditLogs.AnyAsync(a => a.EntityType == "Payment" && a.EntityId == payment.PaymentId.ToString() &&
                        a.ActorUserId == refund.RequestedByUserId && a.ActionCode == "refund.requested");
                if (cancellation)
                {
                    if (session is null) return false;
                    var remaining = session.SessionStartAt.UtcDateTime - DateTime.SpecifyKind(refund.CreatedAt, DateTimeKind.Utc);
                    if (!CanReviewCancellation(payment.Amount, refund.Amount, refund.Percentage, remaining, therapist, approve))
                        return false;
                }
            }
        }
        // Review never changes appointment state, including discretionary rejection.
        var now = DateTime.UtcNow;
        refund.ReviewedByAdminUserId = admin; refund.ReviewedAt = now;
        refund.Status = approve ? "Completed" : "Rejected";
        if (approve) { refund.CompletedAt = now; refund.ProviderRefundReference = "DEMO-REF-" + Guid.NewGuid().ToString("N"); }
        if (payment.ConsultationRequestId is int requestId &&
            await db.Users.AnyAsync(u => u.UserId == payment.PayingUserId && u.AccountStatus == "Active"))
            db.Notifications.Add(new Notification { RecipientUserId = payment.PayingUserId,
                NotificationType = "ConsultationUpdate", ResourceKey = approve ? "refund.demo.completed" : "refund.demo.rejected",
                ConsultationRequestId = requestId, CreatedAt = now });
        if(payment.GroupParticipationId is int participation &&
            await db.GroupSessionParticipations.Where(p=>p.ParticipationId==participation).Select(p=> (int?)p.GroupSessionId).SingleOrDefaultAsync() is int group)
            TherapistCompletionOperations.GroupNotice(db,payment.PayingUserId,group,participation,
                approve?"group.refund.completed":"group.refund.rejected",now);
        db.AuditLogs.Add(new AuditLog { ActorUserId = admin, ActionCode = "refund.demo." + refund.Status.ToLowerInvariant(),
            EntityType = "Refund", EntityId = refundId.ToString(), OccurredAt = now });
                await db.SaveChangesAsync();
        if (approve)
        {
            var original = await db.TherapistSettlementItems.SingleOrDefaultAsync(i=>i.PaymentId==payment.PaymentId);
            if (original is not null)
            {
                var source=await db.TherapistSettlements.SingleAsync(x=>x.SettlementId==original.SettlementId);
                if(source.Status!="Paid") return false;
                var prior=await db.TherapistSettlementAdjustments.Where(x=>x.OriginalSettlementItemId==original.SettlementItemId).ToListAsync();
                var cumulative=original.RefundAmount-prior.Sum(x=>x.GrossAdjustment)+refund.Amount;
                if(cumulative>original.GrossAmount) return false;
                decimal commissionAdjustment=ClosureFinancialPolicy.CommissionAdjustment(original.GrossAmount,
                    original.RefundAmount,original.CommissionAmount,original.CommissionPercentage,
                    prior.Sum(x=>x.GrossAdjustment),prior.Sum(x=>x.CommissionAdjustment),refund.Amount);
                db.TherapistSettlementAdjustments.Add(new(){OriginalSettlementItemId=original.SettlementItemId,RefundId=refundId,
                    GrossAdjustment=-refund.Amount,CommissionAdjustment=commissionAdjustment,NetAdjustment=-refund.Amount-commissionAdjustment,CreatedAt=now});
                // The original settlement identifies the adjustment notice. Multiple
                // adjustments share one notice because the approved key is unique.
                if (!await db.Notifications.AnyAsync(n=>n.SettlementId==source.SettlementId &&
                    n.RecipientUserId==source.TherapistUserId && n.ResourceKey=="settlement.adjusted"))
                    db.Notifications.Add(new(){RecipientUserId=source.TherapistUserId,NotificationType="SettlementUpdate",
                        ResourceKey="settlement.adjusted",SettlementId=source.SettlementId,CreatedAt=now});
                await db.SaveChangesAsync();
            }
        }
        await tx.CommitAsync(); return true;
    }

    public static async Task<bool> CreateSettlementAsync(NafasDbContext db, int admin, int therapist, DateOnly month)
    {
        if (!DemoPaymentOperations.IsDemoDatabase(db) || !ClosureTimePolicy.IsClosedMonth(month,DateTimeOffset.UtcNow)) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await PersonalFinanceOperations.CanFinanceAsync(db, admin, "finance.manage") ||
            await TherapistPricingOperations.LockUserAsync(db, therapist) == 0 ||
            await TherapistPricingOperations.ApprovedApplicationAsync(db, therapist) is null) return false;
        var end = month.AddMonths(1);
        if (await db.TherapistSettlements.AnyAsync(s => s.TherapistUserId == therapist && s.PeriodStart == month)) return false;
        var periodFrom = month.ToDateTime(TimeOnly.MinValue); var periodTo = end.ToDateTime(TimeOnly.MinValue);
        var payments = await (from p in db.Payments
            where p.Status == "Verified" && p.VerifiedAt != null &&
                p.ProviderReference != null && p.ProviderReference.StartsWith("DEMO-") &&
                db.AuditLogs.Any(a => a.EntityType == "Payment" && a.EntityId == p.PaymentId.ToString() &&
                    a.ActorUserId == p.PayingUserId && a.ActionCode == "payment.demo.verified") &&
                (db.TherapistSessions.Any(s => s.ConsultationRequestId == p.ConsultationRequestId &&
                    s.ConsultationRequest.TherapistUserId == therapist && s.AppointmentProposalId != null &&
                    s.SessionStatus == "Completed" && s.SessionEndAt >= new DateTimeOffset(periodFrom, TimeSpan.Zero) &&
                    s.SessionEndAt < new DateTimeOffset(periodTo, TimeSpan.Zero)) ||
                 db.GroupSessionParticipations.Any(gp => gp.ParticipationId == p.GroupParticipationId && gp.Status == "Reserved" &&
                    db.GroupSessions.Any(g => g.GroupSessionId == gp.GroupSessionId && g.TherapistUserId == therapist &&
                        g.LifecycleStatus == "Completed" && g.EndsAt >= new DateTimeOffset(periodFrom, TimeSpan.Zero) &&
                        g.EndsAt < new DateTimeOffset(periodTo, TimeSpan.Zero)))) &&
                !db.TherapistSettlementItems.Any(i => i.PaymentId == p.PaymentId)
            select p).ToListAsync();
        if (payments.Count == 0) return false;
        var items = new List<TherapistSettlementItem>();
        foreach (var p in payments)
        {
            if (await db.Refunds.AnyAsync(r => r.PaymentId == p.PaymentId && (r.Status == "Pending" || r.Status == "Approved"))) return false;
            var rate = await db.PlatformCommissionRates.SingleOrDefaultAsync(r => r.EffectiveFrom <= p.VerifiedAt &&
                r.CreatedAt <= p.VerifiedAt && (r.EffectiveTo == null || r.EffectiveTo > p.VerifiedAt));
            if (rate is null) return false;
            var refund = await db.Refunds.Where(r => r.PaymentId == p.PaymentId && r.Status == "Completed")
                .SumAsync(r => (decimal?)r.Amount) ?? 0;
            if (refund >= p.Amount) continue;
            var commission = ClosureFinancialPolicy.Commission(p.Amount-refund,rate.Percentage);
            if (commission < 0 || p.Amount-refund-commission<0) return false;
            items.Add(new TherapistSettlementItem { PaymentId = p.PaymentId, CommissionRateId = rate.CommissionRateId,
                CommissionPercentage = rate.Percentage, GrossAmount = p.Amount, RefundAmount = refund,
                CommissionAmount = commission, NetAmount = p.Amount - refund - commission });
        }
                var pending=await (from a in db.TherapistSettlementAdjustments
            join i in db.TherapistSettlementItems on a.OriginalSettlementItemId equals i.SettlementItemId
            join original in db.TherapistSettlements on i.SettlementId equals original.SettlementId
            where a.SettlementId==null && original.TherapistUserId==therapist
            orderby a.CreatedAt,a.AdjustmentId select a).ToListAsync();
        if(items.Count==0) return false;
        decimal adjustment=pending.Sum(x=>x.NetAdjustment);
        if(items.Sum(i=>i.NetAmount)+adjustment<0) return false;
        var settlement = new TherapistSettlement { AdjustmentNetAmount=adjustment, TherapistUserId = therapist, PeriodStart = month, PeriodEnd = end,
            GrossAmount = items.Sum(i => i.GrossAmount), RefundAmount = items.Sum(i => i.RefundAmount),
            CommissionAmount = items.Sum(i => i.CommissionAmount), NetAmount = items.Sum(i => i.NetAmount)+adjustment,
            Status = "Draft", CreatedAt = DateTime.UtcNow };
        db.TherapistSettlements.Add(settlement); await db.SaveChangesAsync();
        foreach (var item in items) { item.SettlementId = settlement.SettlementId; db.TherapistSettlementItems.Add(item); }
        foreach(var a in pending) a.SettlementId=settlement.SettlementId;
        db.Notifications.Add(new Notification {RecipientUserId=therapist,NotificationType="SettlementUpdate",ResourceKey="settlement.draft",SettlementId=settlement.SettlementId,CreatedAt=DateTime.UtcNow});
        db.AuditLogs.Add(new AuditLog { ActorUserId = admin, ActionCode = "settlement.demo.draft",
            EntityType = "TherapistSettlement", EntityId = settlement.SettlementId.ToString(), OccurredAt = DateTime.UtcNow });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }

    public static async Task<bool> ReviewSettlementAsync(NafasDbContext db, int admin, long id, bool complete)
    {
        if (!DemoPaymentOperations.IsDemoDatabase(db)) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await PersonalFinanceOperations.CanFinanceAsync(db, admin, "finance.manage")) return false;
        var row = await db.TherapistSettlements.SingleOrDefaultAsync(s => s.SettlementId == id);
        if (row is null || row.Status != (complete ? "Approved" : "Draft")) return false;
        if(await TherapistPricingOperations.LockUserAsync(db,row.TherapistUserId)==0) return false;
        var now = DateTime.UtcNow;
        decimal allocated=await db.TherapistSettlementAdjustments.Where(a=>a.SettlementId==id).SumAsync(a=>(decimal?)a.NetAdjustment)??0m;
        if(allocated!=row.AdjustmentNetAmount || row.NetAmount!=row.GrossAmount-row.RefundAmount-row.CommissionAmount+allocated) return false;
        if(await (from a in db.TherapistSettlementAdjustments join i in db.TherapistSettlementItems on a.OriginalSettlementItemId equals i.SettlementItemId join s in db.TherapistSettlements on i.SettlementId equals s.SettlementId where a.SettlementId==null && s.TherapistUserId==row.TherapistUserId select a).AnyAsync()) return false;
        if (complete) { row.Status = "Paid"; row.PaidAt = now; row.PaymentReference = row.NetAmount==0 ?
            "DEMO-NO-PAYOUT-"+id : "DEMO-SET-" + Guid.NewGuid().ToString("N"); }
        else { row.Status = "Approved"; row.ApprovedAt = now; row.ReviewedByAdminUserId = admin; }
        db.Notifications.Add(new Notification {RecipientUserId=row.TherapistUserId,NotificationType="SettlementUpdate",ResourceKey=complete?"settlement.completed":"settlement.approved",SettlementId=id,CreatedAt=now});
        db.AuditLogs.Add(new AuditLog { ActorUserId = admin, ActionCode = complete ? "settlement.demo.completed" : "settlement.demo.approved",
            EntityType = "TherapistSettlement", EntityId = id.ToString(), OccurredAt = now });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
}



