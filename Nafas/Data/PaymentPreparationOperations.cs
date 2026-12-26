using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

// Payment preparation only. No client-supplied amount or provider success can activate a service.
public static class PaymentPreparationOperations
{
    public sealed record Result(long PaymentId, string Status);
    public static async Task<Result?> PrepareAsync(NafasDbContext db, int actor, string target, long id, bool withinTransaction = false)
    {
        if (id <= 0 || target is not ("Personal" or "Family" or "Consultation" or "Group")) return null;
        if (withinTransaction && db.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        await using var tx = withinTransaction ? null : await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var locked = await db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={actor}").ToListAsync();
        if (locked.Count == 0) return null;
        var user = await db.Users.AsNoTracking().Include(u => u.Role).SingleOrDefaultAsync(u => u.UserId == actor && u.AccountStatus == "Active");
        if (user is null || user.Role.RoleName is not ("Personal User" or "Family Member")) return null;
        var now = DateTime.UtcNow;
        long? subscription = null; int? consultation = null; int? group = null;
        decimal amount; string currency;
        if (target is "Personal" or "Family")
        {
            var role = target == "Personal" ? "Personal User" : "Family Member";
            if (user.Role.RoleName != role || id > int.MaxValue ||
                (target == "Personal" && !await db.UserProfiles.AnyAsync(p => p.UserId == actor && p.OnboardingCompletedAt != null))) return null;
            var plan = await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p => p.PlanId == (int)id &&
                p.SubscriptionType == target && p.PlanCode != "PersonalTrial" && p.PlanStatus == "Approved" &&
                p.ApprovedAt != null && p.ApprovedAt <= now && p.ApprovedByAdminUserId != null &&
                db.Users.Any(a => a.UserId == p.ApprovedByAdminUserId && a.Role.RoleName == "Admin") &&
                p.EffectiveFrom <= now && (p.EffectiveTo == null || p.EffectiveTo > now));
            if (plan is null || plan.Price <= 0 || plan.CurrencyCode != "JOD") return null;
            if (plan.BillingPeriodCode is not ("Monthly" or "Yearly")) return null;
            var existing = await db.Subscriptions.SingleOrDefaultAsync(s => s.UserId == actor && s.SubscriptionType == target &&
                s.SubscriptionStatus == "Pending" && s.PlanId == plan.PlanId);
            if (existing is null)
            {
                if (await db.Subscriptions.AnyAsync(s => s.UserId == actor && s.SubscriptionType == target &&
                    s.SubscriptionStatus == "Pending") ||
                    await SubscriptionUpgradeOperations.HasBlockingCurrentAsync(db, actor, target, now)) return null;
                existing = new Subscription { UserId = actor, PlanId = plan.PlanId, SubscriptionType = target,
                    SubscriptionStatus = "Pending", IsCurrent = false, CreatedAt = now };
                db.Subscriptions.Add(existing); await db.SaveChangesAsync();
                db.Notifications.Add(new Notification { RecipientUserId = actor, NotificationType = "SubscriptionUpdate",
                    ResourceKey = "subscription.request.pending", SubscriptionId = existing.SubscriptionId, CreatedAt = now });
            }
            subscription = existing.SubscriptionId; amount = plan.Price; currency = plan.CurrencyCode;
        }
        else if (target == "Consultation")
        {
            if (id > int.MaxValue) return null;
            var request = await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(r =>
                r.ConsultationRequestId == (int)id && r.RequesterUserId == actor && r.RequestStatus == "Accepted");
            if (request is null || !await ConsultationOperations.CanProgressForCareAsync(db, request) ||
                request.PriceAmountSnapshot is not decimal price || price <= 0 || request.PriceCurrencySnapshot != "JOD") return null;
            // A previously verified payment is reused for the same request after a proposal change.
            var paid = await db.Payments.AsNoTracking().AnyAsync(p => p.ConsultationRequestId == request.ConsultationRequestId &&
                p.PayingUserId == actor && p.Status == "Verified");
            if (!paid && !await AppointmentOperations.CanPreparePaymentAsync(db, request)) return null;
            consultation = request.ConsultationRequestId; amount = price; currency = "JOD";
        }
        else
        {
            if (user.Role.RoleName != "Personal User" || id > int.MaxValue ||
                !await ClinicalSafetyGroupOperations.PaidEligibleAsync(db, actor)) return null;
            var row = await (from p in db.GroupSessionParticipations.AsNoTracking()
                join g in db.GroupSessions.AsNoTracking() on p.GroupSessionId equals g.GroupSessionId
                where p.ParticipationId == (int)id && p.PersonalUserId == actor && p.Status == "Reserved" &&
                    p.PaymentDeadline > now && g.PublicationStatus == "Approved" && g.StartsAt > new DateTimeOffset(now, TimeSpan.Zero)
                select new { p, g }).SingleOrDefaultAsync();
            if (row is null || row.g.Price <= 0 || row.g.Currency != "JOD" || row.g.PriceProposalId is not int proposal ||
                await TherapistPricingOperations.ApprovedApplicationAsync(db, row.g.TherapistUserId) is null ||
                !await db.TherapistPriceReviewHistories.AnyAsync(r => r.PriceProposalId == proposal && r.Decision == "Approved") ||
                await db.TherapistPriceReviewHistories.AnyAsync(r => r.PriceProposalId == proposal && r.Decision == "Withdrawn") ||
                !await db.TherapistPriceProposals.AnyAsync(p => p.PriceProposalId == proposal &&
                    p.TherapistUserId == row.g.TherapistUserId && p.ServiceType == "Group" && p.Amount == row.g.Price && p.Currency == row.g.Currency)) return null;
            group = row.p.ParticipationId; amount = row.g.Price; currency = row.g.Currency;
        }
        var previous = await db.Payments.Where(p => p.SubscriptionId == subscription && p.ConsultationRequestId == consultation &&
            p.GroupParticipationId == group && (p.Status == "Pending" || p.Status == "Verified"))
            .OrderByDescending(p => p.PaymentId).FirstOrDefaultAsync();
        if (previous is not null)
        {
            if (previous.PayingUserId != actor || previous.Amount != amount || previous.Currency != currency) return null;
            if (tx is not null) await tx.CommitAsync(); return new(previous.PaymentId, previous.Status);
        }
        var payment = new Payment { PayingUserId = actor, SubscriptionId = subscription, ConsultationRequestId = consultation,
            GroupParticipationId = group, Amount = amount, Currency = currency, Status = "Pending", CreatedAt = now };
        db.Payments.Add(payment); await db.SaveChangesAsync();
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "payment.prepared", EntityType = "Payment",
            EntityId = payment.PaymentId.ToString(), OccurredAt = now });
        await db.SaveChangesAsync(); if (tx is not null) await tx.CommitAsync();
        return new(payment.PaymentId, payment.Status);
    }

    public static async Task<bool> CancelPreparedAsync(NafasDbContext db, int actor, long id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var locked = await db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={actor}").ToListAsync();
        if (locked.Count == 0 || !await db.Users.AnyAsync(u => u.UserId == actor && u.AccountStatus == "Active" &&
            (u.Role.RoleName == "Personal User" || u.Role.RoleName == "Family Member"))) return false;
        var payment = await db.Payments.SingleOrDefaultAsync(p => p.PaymentId == id && p.PayingUserId == actor &&
            p.Status == "Pending" && p.ProviderReference == null && p.VerifiedAt == null);
        if (payment is null) return false;
        payment.Status = "Cancelled";
        if (payment.SubscriptionId is long subscriptionId &&
            !await db.Payments.AnyAsync(p => p.SubscriptionId == subscriptionId && p.PaymentId != id &&
                (p.Status == "Pending" || p.Status == "Verified")))
        {
            var subscription = await db.Subscriptions.SingleOrDefaultAsync(s => s.SubscriptionId == subscriptionId &&
                s.UserId == actor && s.SubscriptionStatus == "Pending" && !s.IsCurrent);
            if (subscription is not null) { subscription.SubscriptionStatus = "Cancelled"; subscription.UpdatedAt = DateTime.UtcNow; }
        }
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "payment.preparation.cancelled",
            EntityType = "Payment", EntityId = id.ToString(), OccurredAt = DateTime.UtcNow });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static Task<Payment?> ReadOwnAsync(NafasDbContext db, int actor, long id) =>
        db.Payments.AsNoTracking().SingleOrDefaultAsync(p => p.PaymentId == id && p.PayingUserId == actor &&
            db.Users.Any(u => u.UserId == actor && u.AccountStatus == "Active" &&
                (u.Role.RoleName == "Personal User" || u.Role.RoleName == "Family Member")));
}
