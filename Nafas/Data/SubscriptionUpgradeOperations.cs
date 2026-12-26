using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

// Called while the account row is locked in the payment transaction.
public static class SubscriptionUpgradeOperations
{
    public static async Task<Subscription?> FindTrialAsync(NafasDbContext db, int user, string type, DateTime now)
    {
        if (type != "Personal" || !await PersonalFinanceOperations.TrialAccessAsync(db, user, now)) return null;
        return await db.Subscriptions.SingleOrDefaultAsync(s => s.UserId == user && s.SubscriptionType == type &&
            s.IsCurrent && s.SubscriptionStatus == "Trial" && s.ValidFrom < now && s.ValidTo > now);
    }

    public static async Task<bool> HasBlockingCurrentAsync(NafasDbContext db, int user, string type, DateTime now)
    {
        var trial = await FindTrialAsync(db, user, type, now);
        var allowedId = trial?.SubscriptionId;
        return await db.Subscriptions.AnyAsync(s => s.UserId == user && s.SubscriptionType == type &&
            (s.IsCurrent || s.SubscriptionStatus == "Cancelled") && s.ValidTo > now &&
            (!allowedId.HasValue || s.SubscriptionId != allowedId.Value));
    }

    // Preserve TrialEndsAt and ValidFrom as immutable historical facts.
    // The caller saves this change before activating the paid row in the same transaction.
    public static void EndTrialForVerifiedUpgrade(NafasDbContext db, Subscription trial, int actor, DateTime now)
    {
        trial.SubscriptionStatus = "Expired";
        trial.IsCurrent = false;
        trial.ValidTo = now;
        trial.UpdatedAt = now;
        db.AuditLogs.Add(new AuditLog { ActorUserId = actor, ActionCode = "subscription.trial.upgraded",
            EntityType = "Subscription", EntityId = trial.SubscriptionId.ToString(), OccurredAt = now });
    }
}
