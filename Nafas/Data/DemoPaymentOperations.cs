using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public static class DemoPaymentOperations
{
    public const string DatabaseName = "NafasDB_Demo";
    public static bool IsDemoDatabase(NafasDbContext db) =>
        db.Database.GetDbConnection().Database.Equals(DatabaseName, StringComparison.OrdinalIgnoreCase) ||
        DemoDatabasePolicy.IsTherapistConnection(db.Database.GetDbConnection().ConnectionString);

    public static bool IsVerifiedDatabase(NafasDbContext db, string actualName) =>
        IsDemoDatabase(db) && string.Equals(actualName, db.Database.GetDbConnection().Database, StringComparison.Ordinal);

    // Call only from the server-controlled Demo endpoint. Never accept amounts or references.
    public static async Task<bool> ProcessAsync(NafasDbContext db, int actor, long paymentId, string outcome)
    {
        if (!IsDemoDatabase(db) || outcome is not ("Successful" or "Failed" or "Cancelled" or "Pending")) return false;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await TherapistPricingOperations.LockUserAsync(db, actor) == 0) return false;
        var payment = await db.Payments.SingleOrDefaultAsync(p => p.PaymentId == paymentId && p.PayingUserId == actor);
        if (payment is null || !await db.Users.AnyAsync(u => u.UserId == actor && u.AccountStatus == "Active" &&
            (u.Role.RoleName == "Personal User" || u.Role.RoleName == "Family Member"))) return false;
        // A retry never changes the recorded result or reactivates the service.
        if (payment.Status != "Pending") { await tx.CommitAsync(); return true; }
        var now = DateTime.UtcNow;
        if (payment.Currency != "JOD" || payment.Amount <= 0) return false;
        Subscription? subscription = null;
        GroupSessionParticipation? participation = null;
        if (payment.SubscriptionId is long subId)
        {
            subscription = await db.Subscriptions.SingleOrDefaultAsync(s => s.SubscriptionId == subId && s.UserId == actor &&
                s.SubscriptionStatus == "Pending" && !s.IsCurrent);
            if (subscription is null) return false;
            var plan = await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p => p.PlanId == subscription.PlanId &&
                p.SubscriptionType == subscription.SubscriptionType && p.PlanStatus == "Approved" && p.ApprovedAt <= now &&
                p.ApprovedByAdminUserId != null && db.Users.Any(a => a.UserId == p.ApprovedByAdminUserId && a.Role.RoleName == "Admin") &&
                p.EffectiveFrom <= now && (p.EffectiveTo == null || p.EffectiveTo > now));
            if (plan is null || plan.Price != payment.Amount || plan.CurrencyCode != payment.Currency ||
                plan.Price <= 0 || plan.PlanCode == "PersonalTrial" || plan.BillingPeriodCode is not ("Monthly" or "Yearly") ||
                await SubscriptionUpgradeOperations.HasBlockingCurrentAsync(db, actor, subscription.SubscriptionType, now)) return false;
            var role = subscription.SubscriptionType == "Personal" ? "Personal User" : "Family Member";
            if (!await db.Users.AnyAsync(u => u.UserId == actor && u.Role.RoleName == role) ||
                (role == "Personal User" && !await db.UserProfiles.AnyAsync(p => p.UserId == actor && p.OnboardingCompletedAt != null))) return false;
        }
        else if (payment.ConsultationRequestId is int requestId)
        {
            var request = await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(r => r.ConsultationRequestId == requestId &&
                r.RequesterUserId == actor && r.RequestStatus == "Accepted");
            if (request is null || request.PriceAmountSnapshot != payment.Amount || request.PriceCurrencySnapshot != payment.Currency ||
                !await ConsultationOperations.CanProgressForCareAsync(db, request) ||
                !await AppointmentOperations.CanPreparePaymentAsync(db, request)) return false;
        }
        else if (payment.GroupParticipationId is int participationId)
        {
            participation = await db.GroupSessionParticipations.SingleOrDefaultAsync(p => p.ParticipationId == participationId &&
                p.PersonalUserId == actor && p.Status == "Reserved" && p.PaymentDeadline > now);
            if (participation is null || !await ClinicalSafetyGroupOperations.PaidEligibleAsync(db, actor)) return false;
            _ = await db.Database.SqlQuery<int>($"SELECT GroupSessionID AS Value FROM dbo.GroupSessions WITH (UPDLOCK,HOLDLOCK) WHERE GroupSessionID={participation.GroupSessionId}").ToListAsync();
            var group = await db.GroupSessions.AsNoTracking().SingleOrDefaultAsync(g => g.GroupSessionId == participation.GroupSessionId &&
                g.PublicationStatus == "Approved" && g.StartsAt > new DateTimeOffset(now, TimeSpan.Zero));
            if (group is null || group.LifecycleStatus != "Open" || group.Price != payment.Amount || group.Currency != payment.Currency ||
                await TherapistPricingOperations.ApprovedApplicationAsync(db, group.TherapistUserId) is null ||
                group.PriceProposalId is not int proposal ||
                !await db.TherapistPriceProposals.AnyAsync(p => p.PriceProposalId == proposal &&
                    p.TherapistUserId == group.TherapistUserId && p.ServiceType == "Group" &&
                    p.Amount == group.Price && p.Currency == group.Currency) ||
                !await db.TherapistPriceReviewHistories.AnyAsync(r => r.PriceProposalId == proposal && r.Decision == "Approved") ||
                await db.TherapistPriceReviewHistories.AnyAsync(r => r.PriceProposalId == proposal && r.Decision == "Withdrawn") ||
                await db.GroupSessionParticipations.CountAsync(p => p.GroupSessionId == group.GroupSessionId &&
                    p.Status == "Reserved" && (p.PaymentDeadline > now || db.Payments.Any(v =>
                        v.GroupParticipationId == p.ParticipationId && v.Status == "Verified"))) > group.Capacity) return false;
        }
        else return false;
        if (outcome == "Pending") { await tx.CommitAsync(); return true; }
        payment.ProviderReference = "DEMO-" + Guid.NewGuid().ToString("N");
        payment.Status = outcome == "Successful" ? "Verified" : outcome;
        if (outcome == "Successful") payment.VerifiedAt = now;
        await db.SaveChangesAsync();
        if (subscription is not null)
        {
            if (outcome == "Successful")
            {
                var trial = await SubscriptionUpgradeOperations.FindTrialAsync(db, actor, subscription.SubscriptionType, now);
                if (trial is not null)
                {
                    SubscriptionUpgradeOperations.EndTrialForVerifiedUpgrade(db, trial, actor, now);
                    await db.SaveChangesAsync();
                }
                else if (subscription.SubscriptionType == "Personal")
                {
                    // A pending payment can be confirmed after the trial expires,
                    // before the normal lazy expiry action has run.
                    var expiredTrial = await db.Subscriptions.SingleOrDefaultAsync(s => s.UserId == actor &&
                        s.SubscriptionType == "Personal" && s.SubscriptionStatus == "Trial" &&
                        s.IsCurrent && s.TrialEndsAt <= now);
                    if (expiredTrial is not null)
                    {
                        expiredTrial.SubscriptionStatus = "Expired";
                        expiredTrial.IsCurrent = false;
                        expiredTrial.UpdatedAt = now;
                        await db.SaveChangesAsync();
                    }
                }
                var period = await db.SubscriptionPlans.Where(p => p.PlanId == subscription.PlanId).Select(p => p.BillingPeriodCode).SingleAsync();
                subscription.SubscriptionStatus = "Active"; subscription.IsCurrent = true;
                subscription.ValidFrom = now; subscription.ValidTo = period == "Monthly" ? now.AddMonths(1) : now.AddYears(1);
                subscription.ActivatedAt = now; subscription.ActivationSource = "DemoPayment";
                subscription.PaymentReference = payment.ProviderReference;
                db.Notifications.Add(new Notification { RecipientUserId = actor, NotificationType = "SubscriptionUpdate",
                    ResourceKey = "subscription.demo.activated", SubscriptionId = subscription.SubscriptionId, CreatedAt = now });
            }
            else
            {
                subscription.SubscriptionStatus = "Cancelled";
                db.Notifications.Add(new Notification { RecipientUserId = actor, NotificationType = "SubscriptionUpdate",
                    ResourceKey = "subscription.demo.not-activated", SubscriptionId = subscription.SubscriptionId, CreatedAt = now });
            }
            subscription.UpdatedAt = now;
        }
        if (participation is not null && outcome == "Successful")
        {
            TherapistCompletionOperations.GroupNotice(db, actor, participation.GroupSessionId, participation.ParticipationId,
                "group.participation.paid", now);
            // The verified payment is already saved in this transaction. Lock the unique
            // notification key so concurrent retries cannot insert a duplicate.
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO dbo.Notifications
                    (RecipientUserID, NotificationType, ResourceKey, GroupSessionID, ParticipationID, CreatedAt)
                SELECT g.TherapistUserID, N'GroupParticipation', N'group.participation.payment.received',
                       g.GroupSessionID, {participation.ParticipationId}, {now}
                FROM dbo.GroupSessions g
                WHERE g.GroupSessionID = {participation.GroupSessionId}
                  AND NOT EXISTS (
                    SELECT 1 FROM dbo.Notifications n WITH (UPDLOCK, HOLDLOCK)
                    WHERE n.RecipientUserID = g.TherapistUserID AND n.GroupSessionID = g.GroupSessionID
                      AND n.ParticipationID = {participation.ParticipationId}
                      AND n.ResourceKey = N'group.participation.payment.received')
                """);
        }
        if (payment.ConsultationRequestId is int consultationId)
            db.Notifications.Add(new Notification { RecipientUserId = actor, NotificationType = "ConsultationUpdate",
                ResourceKey = outcome == "Successful" ? "consultation.payment.demo" : "consultation.payment.demo.failed",
                ConsultationRequestId = consultationId, CreatedAt = now });
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "payment.demo." + payment.Status.ToLowerInvariant(),
            EntityType = "Payment", EntityId = paymentId.ToString(), OccurredAt = now });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
}

