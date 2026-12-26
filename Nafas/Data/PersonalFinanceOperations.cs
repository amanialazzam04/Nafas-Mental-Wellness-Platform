using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;
namespace Nafas.Data;
public static class PersonalFinanceOperations
{
    static readonly string[] Goals=["emotional-wellbeing","understand-feelings","daily-habits","manage-stress","professional-support"];
    static readonly string[] Interests=["mindfulness","relationships","sleep","emotions"];
    static readonly string[] Activities=["breathing","journaling","movement"];
    public static bool Valid(PersonalOnboardingViewModel m) => m.Goals.All(Goals.Contains) && m.Interests.All(Interests.Contains) && m.Activities.All(Activities.Contains) && (string.IsNullOrEmpty(m.SupportStyle)||m.SupportStyle is "listen" or "learn" or "steps");
    public static async Task<PersonalOnboardingViewModel> ReadAsync(NafasDbContext db,int id) => new() {
        PreferredLanguage=await db.UserProfiles.AsNoTracking().Where(x=>x.UserId==id).Select(x=>x.PreferredLanguage).SingleOrDefaultAsync(),
        SupportStyle=await db.PersonalOnboardingPreferences.AsNoTracking().Where(x=>x.UserId==id).Select(x=>x.SupportStyle).SingleOrDefaultAsync(),
        Goals=await db.PersonalOnboardingGoals.AsNoTracking().Where(x=>x.UserId==id).Select(x=>x.GoalCode).ToListAsync(),
        Interests=await db.PersonalOnboardingInterests.AsNoTracking().Where(x=>x.UserId==id).Select(x=>x.InterestCode).ToListAsync(),
        Activities=await db.PersonalOnboardingActivities.AsNoTracking().Where(x=>x.UserId==id).Select(x=>x.ActivityCode).ToListAsync()
    };
    public static async Task<bool> SaveAsync(NafasDbContext db,int id,PersonalOnboardingViewModel m,bool complete)
    {
        if(!Valid(m)||(!string.IsNullOrEmpty(m.PreferredLanguage)&&m.PreferredLanguage is not ("ar" or "en"))) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(await TherapistPricingOperations.LockUserAsync(db,id)==0 || !await PersonalWellnessOperations.ActiveAsync(db,id)) return false;
        var profile=await db.UserProfiles.SingleOrDefaultAsync(x=>x.UserId==id);
        if(profile is null) return false;
        var pref=await db.PersonalOnboardingPreferences.SingleOrDefaultAsync(x=>x.UserId==id);
        if(pref is null) {pref=new(){UserId=id,CreatedAt=DateTime.UtcNow}; db.PersonalOnboardingPreferences.Add(pref);}
        pref.SupportStyle=string.IsNullOrEmpty(m.SupportStyle)?null:m.SupportStyle; pref.UpdatedAt=DateTime.UtcNow;
        await db.PersonalOnboardingGoals.Where(x=>x.UserId==id).ExecuteDeleteAsync();
        await db.PersonalOnboardingInterests.Where(x=>x.UserId==id).ExecuteDeleteAsync();
        await db.PersonalOnboardingActivities.Where(x=>x.UserId==id).ExecuteDeleteAsync();
        foreach(var v in m.Goals.Distinct()) db.PersonalOnboardingGoals.Add(new(){UserId=id,GoalCode=v,SelectedAt=DateTime.UtcNow});
        foreach(var v in m.Interests.Distinct()) db.PersonalOnboardingInterests.Add(new(){UserId=id,InterestCode=v,SelectedAt=DateTime.UtcNow});
        foreach(var v in m.Activities.Distinct()) db.PersonalOnboardingActivities.Add(new(){UserId=id,ActivityCode=v,SelectedAt=DateTime.UtcNow});
        if(m.PreferredLanguage is "ar" or "en") profile.PreferredLanguage=m.PreferredLanguage;
        if(complete) profile.OnboardingCompletedAt ??= DateTime.UtcNow;
        profile.UpdatedAt=DateTime.UtcNow;
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static Task<bool> CanFinanceAsync(NafasDbContext db,int id,string permission) =>
        db.Users.AsNoTracking().AnyAsync(u=>u.UserId==id && u.AccountStatus=="Active" && u.Role.RoleName=="Admin" &&
            u.AdminPermissionAssignmentAdminUsers.Any(p=>p.RevokedAt==null && p.Permission.PermissionCode==permission));
    public static async Task<bool> SavePlanAsync(NafasDbContext db,int admin,string code,string type,string period,decimal price,DateTime from,DateTime? to)
    {
        if(string.IsNullOrWhiteSpace(code)||code.Trim().Length>60||type is not ("Personal" or "Family")||
           string.IsNullOrWhiteSpace(period)||period.Trim().Length>30||price<0||price>99999999.999m||
           decimal.Round(price,3)!=price||to<=from||from.Kind!=DateTimeKind.Utc||to?.Kind==DateTimeKind.Local) return false;
        if ((code.Trim().Equals("PersonalTrial",StringComparison.OrdinalIgnoreCase) ||
             period.Trim().Equals("Trial72Hours",StringComparison.OrdinalIgnoreCase)) &&
            !(code.Trim()=="PersonalTrial" && period.Trim()=="Trial72Hours" && type=="Personal" && price==0)) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await CanFinanceAsync(db,admin,"pricing.manage")) return false;
        _=await db.Database.SqlQueryRaw<long>("SELECT COUNT_BIG(*) AS Value FROM dbo.SubscriptionPlans WITH (TABLOCKX,HOLDLOCK)").SingleAsync();
        code=code.Trim(); period=period.Trim();
        var version=(await db.SubscriptionPlans.Where(p=>p.PlanCode==code).MaxAsync(p=>(int?)p.PlanVersion)??0)+1;
        db.SubscriptionPlans.Add(new(){PlanCode=code,PlanVersion=version,SubscriptionType=type,BillingPeriodCode=period,
            Price=price,CurrencyCode="JOD",PlanStatus="Draft",EffectiveFrom=from,EffectiveTo=to,CreatedByAdminUserId=admin,CreatedAt=DateTime.UtcNow});
        db.AuditLogs.Add(new(){ActorUserId=admin,ActionCode="SubscriptionPlanDraft",EntityType="SubscriptionPlans",EntityId=code,OccurredAt=DateTime.UtcNow});
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<bool> ReviewPlanAsync(NafasDbContext db,int admin,int planId,string decision)
    {
        if(decision is not ("Approved" or "Retired")) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await CanFinanceAsync(db,admin,"pricing.manage")) return false;
        _=await db.Database.SqlQueryRaw<long>("SELECT COUNT_BIG(*) AS Value FROM dbo.SubscriptionPlans WITH (TABLOCKX,HOLDLOCK)").SingleAsync();
        var plan=await db.SubscriptionPlans.SingleOrDefaultAsync(p=>p.PlanId==planId);
        if(plan is null || (decision=="Approved"&&plan.PlanStatus!="Draft") || (decision=="Retired"&&plan.PlanStatus!="Approved")) return false;
        if ((plan.PlanCode.Equals("PersonalTrial",StringComparison.OrdinalIgnoreCase) ||
             plan.BillingPeriodCode.Equals("Trial72Hours",StringComparison.OrdinalIgnoreCase)) &&
            !(plan.PlanCode=="PersonalTrial" && plan.BillingPeriodCode=="Trial72Hours" &&
              plan.SubscriptionType=="Personal" && plan.Price==0)) return false;
        if(decision=="Approved" && await db.SubscriptionPlans.AnyAsync(p=>p.PlanId!=planId && p.PlanCode==plan.PlanCode &&
          p.SubscriptionType==plan.SubscriptionType && p.BillingPeriodCode==plan.BillingPeriodCode && p.PlanStatus=="Approved" &&
          (p.EffectiveTo==null || p.EffectiveTo>plan.EffectiveFrom) && (plan.EffectiveTo==null || p.EffectiveFrom<plan.EffectiveTo))) return false;
        plan.PlanStatus=decision;
        if(decision=="Approved") {plan.ApprovedAt=DateTime.UtcNow;plan.ApprovedByAdminUserId=admin;}
        db.AuditLogs.Add(new(){ActorUserId=admin,ActionCode="SubscriptionPlan"+decision,EntityType="SubscriptionPlans",EntityId=planId.ToString(),OccurredAt=DateTime.UtcNow});
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<bool> AddCommissionAsync(NafasDbContext db,int admin,decimal percentage,DateTime from,DateTime? to,string reason)
    {
        if(percentage<0||percentage>100||decimal.Round(percentage,2)!=percentage||to<=from||from.Kind!=DateTimeKind.Utc||
           to?.Kind==DateTimeKind.Local||string.IsNullOrWhiteSpace(reason)||reason.Length>1000) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await CanFinanceAsync(db,admin,"finance.manage")) return false;
        _=await db.Database.SqlQueryRaw<long>("SELECT COUNT_BIG(*) AS Value FROM dbo.PlatformCommissionRates WITH (TABLOCKX,HOLDLOCK)").SingleAsync();
        if(await db.PlatformCommissionRates.AnyAsync(r=>(r.EffectiveTo==null||r.EffectiveTo>from)&&(to==null||r.EffectiveFrom<to))) return false;
        db.PlatformCommissionRates.Add(new(){Percentage=percentage,EffectiveFrom=from,EffectiveTo=to,ConfiguredByAdminUserId=admin,ChangeReason=reason.Trim(),CreatedAt=DateTime.UtcNow});
        db.AuditLogs.Add(new(){ActorUserId=admin,ActionCode="CommissionConfigured",EntityType="PlatformCommissionRates",OccurredAt=DateTime.UtcNow});
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    // Neither arbitrary source strings nor browser state prove a payment.
    public static IQueryable<Subscription> TrustedSubscriptions(NafasDbContext db,string type,DateTime now)
    {
        if(type is not ("Personal" or "Family")) return db.Subscriptions.Where(s=>false);
        string role=type=="Personal"?"Personal User":"Family Member";
        bool demo = DemoPaymentOperations.IsDemoDatabase(db);
        // Verified payment records are written only by a future trusted server verifier.
        // No public action in this phase can create or verify payments or activate subscriptions.
        return (from s in db.Subscriptions.AsNoTracking()
            join p in db.SubscriptionPlans.AsNoTracking() on s.PlanId equals p.PlanId
            join pay in db.Payments.AsNoTracking() on s.SubscriptionId equals pay.SubscriptionId
            join u in db.Users.AsNoTracking() on s.UserId equals u.UserId
            where u.AccountStatus=="Active" && u.Role.RoleName==role &&
                s.SubscriptionType==type && p.SubscriptionType==type && p.PlanCode!="PersonalTrial" &&
                ((s.SubscriptionStatus=="Active" && s.IsCurrent) || (s.SubscriptionStatus=="Cancelled" && !s.IsCurrent)) &&
                s.ValidFrom!=null && s.ValidFrom<=now && s.ValidTo>now && s.ActivatedAt!=null && s.ActivatedAt<=now &&
                (demo ? s.ActivationSource=="DemoPayment" && s.PaymentReference!=null && s.PaymentReference.StartsWith("DEMO-")
                      : s.ActivationSource=="VerifiedPayment") && p.ApprovedAt!=null && p.ApprovedAt<=s.ActivatedAt &&
                p.ApprovedByAdminUserId!=null && db.Users.Any(a=>a.UserId==p.ApprovedByAdminUserId && a.Role.RoleName=="Admin") && (p.PlanStatus=="Approved" || p.PlanStatus=="Retired") &&
                p.EffectiveFrom<=s.ActivatedAt && (p.EffectiveTo==null || p.EffectiveTo>s.ActivatedAt) &&
                pay.PayingUserId==s.UserId && pay.Status=="Verified" && pay.VerifiedAt!=null && pay.VerifiedAt<=s.ActivatedAt &&
                s.PaymentReference!=null && s.PaymentReference==pay.ProviderReference && pay.ProviderReference!=null && pay.ProviderReference.Trim()!="" && pay.Amount==p.Price && pay.Currency==p.CurrencyCode &&
                !db.Refunds.Any(r=>r.PaymentId==pay.PaymentId && (r.Status=="Approved" || r.Status=="Completed"))
            select s);
    }
    public static Task<bool> TrustedPaidAsync(NafasDbContext db,int id,string type,DateTime now) => TrustedSubscriptions(db,type,now).AnyAsync(s=>s.UserId==id);
    public static async Task<bool> CancelRenewalAsync(NafasDbContext db, int user, string type)
    {
        if (type is not ("Personal" or "Family")) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await TherapistPricingOperations.LockUserAsync(db,user)==0) return false;
        var now=DateTime.UtcNow;
        var id=await TrustedSubscriptions(db,type,now).Where(s=>s.UserId==user && s.SubscriptionStatus=="Active" && s.IsCurrent)
            .Select(s=>(long?)s.SubscriptionId).SingleOrDefaultAsync();
        if(id is null) return false;
        var sub=await db.Subscriptions.SingleAsync(s=>s.SubscriptionId==id);
        sub.SubscriptionStatus="Cancelled"; sub.IsCurrent=false; sub.UpdatedAt=now;
        db.AuditLogs.Add(new AuditLog{ActorUserId=user,ActionCode="subscription.renewal.cancelled",
            EntityType="Subscription",EntityId=id.ToString(),OccurredAt=now});
        db.Notifications.Add(new Notification{RecipientUserId=user,NotificationType="SubscriptionUpdate",
            ResourceKey="subscription.renewal.cancelled",SubscriptionId=id,CreatedAt=now});
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<List<TherapistRevenueRow>> TherapistRevenueAsync(NafasDbContext db,int therapist)
    {
        if(await TherapistPricingOperations.ApprovedApplicationAsync(db,therapist) is null) return [];
        bool demo = DemoPaymentOperations.IsDemoDatabase(db);
        var payments=await (from p in db.Payments.AsNoTracking()
            join c in db.ConsultationRequests.AsNoTracking() on p.ConsultationRequestId equals (int?)c.ConsultationRequestId into cs
            from c in cs.DefaultIfEmpty()
            join gp in db.GroupSessionParticipations.AsNoTracking() on p.GroupParticipationId equals (int?)gp.ParticipationId into gs
            from gp in gs.DefaultIfEmpty()
            join g in db.GroupSessions.AsNoTracking() on gp.GroupSessionId equals g.GroupSessionId into groups
            from g in groups.DefaultIfEmpty()
            where p.Status=="Verified" && p.VerifiedAt!=null && p.ProviderReference!=null &&
                (!demo || db.AuditLogs.Any(a=>a.EntityType=="Payment" &&
                    a.EntityId==p.PaymentId.ToString() && a.ActorUserId==p.PayingUserId && a.ActionCode=="payment.demo.verified")) &&
                ((c!=null && c.TherapistUserId==therapist) || (g!=null && g.TherapistUserId==therapist))
            orderby p.CreatedAt descending
            select new {p.PaymentId,Source=c!=null?"Consultation":"Group session",p.Amount,p.Currency,p.VerifiedAt,
                Eligible=db.TherapistSessions.Any(s=>s.ConsultationRequestId==p.ConsultationRequestId && s.AppointmentProposalId!=null && s.SessionStatus=="Completed") || (gp!=null && gp.Status=="Reserved" && g!=null && g.LifecycleStatus=="Completed"),
                Refunds=db.Refunds.Where(r=>r.PaymentId==p.PaymentId && r.Status=="Completed").Sum(r=>(decimal?)r.Amount)??0,
                Item=db.TherapistSettlementItems.Where(i=>i.PaymentId==p.PaymentId &&
                    i.SettlementId!=0).Select(i=>new {i.CommissionAmount,i.NetAmount,
                        Status=db.TherapistSettlements.Where(s=>s.SettlementId==i.SettlementId).Select(s=>s.Status).FirstOrDefault()}).FirstOrDefault()
            }).Take(100).ToListAsync();
        var rates=await db.PlatformCommissionRates.AsNoTracking().ToListAsync();
        return payments.Select(p=>{
            decimal? commission=p.Item?.CommissionAmount, net=p.Item?.NetAmount;
            if (commission is null && p.VerifiedAt.HasValue && p.Eligible)
            {
                var applicable=rates.Where(r=>r.CreatedAt<=p.VerifiedAt && r.EffectiveFrom<=p.VerifiedAt && (r.EffectiveTo==null || r.EffectiveTo>p.VerifiedAt)).ToList();
                if(applicable.Count==1)
                {
                    var value=(p.Amount-p.Refunds)*applicable[0].Percentage/100;
                    if(value>=0) { commission=Math.Round(value,3,MidpointRounding.AwayFromZero); net=p.Amount-p.Refunds-commission; }
                }
            }
            return new TherapistRevenueRow(p.PaymentId,p.Source,p.Amount,p.Refunds,commission,net,p.Currency,p.Item?.Status);
        }).ToList();
    }
    public static async Task<bool> RequestSubscriptionAsync(NafasDbContext db,int user,int planId,string type)
    {
        if(type is not ("Personal" or "Family")) return false;
        string role=type=="Personal"?"Personal User":"Family Member";
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(await TherapistPricingOperations.LockUserAsync(db,user)==0 ||
           !await db.Users.AnyAsync(u=>u.UserId==user && u.AccountStatus=="Active" && u.Role.RoleName==role)) return false;
        var now=DateTime.UtcNow;
        var plan=await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p=>p.PlanId==planId &&
            p.PlanCode!="PersonalTrial" && p.SubscriptionType==type && p.PlanStatus=="Approved" && p.ApprovedAt!=null &&
            p.ApprovedByAdminUserId!=null && db.Users.Any(a=>a.UserId==p.ApprovedByAdminUserId && a.Role.RoleName=="Admin") &&
            p.EffectiveFrom<=now && (p.EffectiveTo==null || p.EffectiveTo>now));
        if(plan is null || await db.Subscriptions.AnyAsync(s=>s.UserId==user && s.SubscriptionType==type &&
            s.SubscriptionStatus=="Pending") || await SubscriptionUpgradeOperations.HasBlockingCurrentAsync(db,user,type,now)) return false;
        var request=new Subscription {UserId=user,PlanId=planId,SubscriptionType=type,SubscriptionStatus="Pending",
            IsCurrent=false,CreatedAt=now};
        db.Subscriptions.Add(request); await db.SaveChangesAsync();
        db.Notifications.Add(new Notification {RecipientUserId=user,NotificationType="SubscriptionUpdate",
            ResourceKey="subscription.request.pending",SubscriptionId=request.SubscriptionId,CreatedAt=now});
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
    public static async Task<bool> TrialEligibleAsync(NafasDbContext db,int id) =>
        await db.Users.AsNoTracking().AnyAsync(u=>u.UserId==id && u.AccountStatus=="Active" && u.Role.RoleName=="Personal User" &&
            u.UserProfile != null && u.UserProfile.OnboardingCompletedAt != null &&
            !db.Subscriptions.Any(s=>s.UserId==id && (s.TrialEndsAt!=null || s.IsCurrent)));

    public static async Task<bool> StartTrialAsync(NafasDbContext db,int id)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(await TherapistPricingOperations.LockUserAsync(db,id)==0 || !await TrialEligibleAsync(db,id)) return false;
        var now=await db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
        var plan=await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p=>
            p.PlanCode=="PersonalTrial" && p.SubscriptionType=="Personal" && p.BillingPeriodCode=="Trial72Hours" &&
            p.Price==0 && p.PlanStatus=="Approved" && p.ApprovedAt!=null && p.ApprovedAt<=now &&
            p.ApprovedByAdminUserId!=null && p.EffectiveFrom<=now && (p.EffectiveTo==null || p.EffectiveTo>now));
        if(plan is null) return false;
        var trial=new Subscription {UserId=id,PlanId=plan.PlanId,SubscriptionType="Personal",SubscriptionStatus="Trial",
            IsCurrent=true,ValidFrom=now,ValidTo=now.AddHours(72),TrialEndsAt=now.AddHours(72),
            ActivatedAt=now,ActivationSource="ServerTrial",CreatedAt=now};
        db.Subscriptions.Add(trial); await db.SaveChangesAsync();
        db.Notifications.Add(new Notification {RecipientUserId=id,NotificationType="SubscriptionUpdate",
            ResourceKey="subscription.trial.activated",SubscriptionId=trial.SubscriptionId,CreatedAt=now});
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }

    // Access is checked against UTC timestamps even before this lazy status update runs.
    public static Task ExpireTrialAsync(NafasDbContext db,int id) => ExpireTrialAtAsync(db,id,null);

    // Internal clock override supports isolated lifecycle verification. Web actions never accept a clock.
    internal static async Task ExpireTrialAtAsync(NafasDbContext db,int id,DateTime? testTimeUtc)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(await TherapistPricingOperations.LockUserAsync(db,id)==0) return;
        var now=testTimeUtc ?? await db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
        var expired=await db.Subscriptions.Where(s=>s.UserId==id && s.SubscriptionType=="Personal" &&
            s.SubscriptionStatus=="Trial" && s.TrialEndsAt<=now).ToListAsync();
        foreach(var s in expired)
        {
            s.SubscriptionStatus="Expired"; s.IsCurrent=false; s.UpdatedAt=now;
            db.Notifications.Add(new Notification {RecipientUserId=id,NotificationType="SubscriptionUpdate",
                ResourceKey="subscription.trial.expired",SubscriptionId=s.SubscriptionId,CreatedAt=now});
        }
        if(expired.Count>0) await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public static Task<bool> TrialAccessAsync(NafasDbContext db,int id,DateTime now) =>
        db.Users.AsNoTracking().AnyAsync(u=>u.UserId==id && u.AccountStatus=="Active" && u.Role.RoleName=="Personal User" &&
            db.Subscriptions.Any(s=>s.UserId==id && s.SubscriptionType=="Personal" && s.SubscriptionStatus=="Trial" &&
                s.IsCurrent && s.ActivationSource=="ServerTrial" && s.ActivatedAt!=null && s.ActivatedAt==s.ValidFrom &&
                s.ValidFrom<=now && s.TrialEndsAt>now && s.ValidTo==s.TrialEndsAt &&
                s.TrialEndsAt==s.ValidFrom!.Value.AddHours(72) &&
                db.SubscriptionPlans.Any(p=>p.PlanId==s.PlanId && p.PlanCode=="PersonalTrial" &&
                    p.SubscriptionType=="Personal" && p.BillingPeriodCode=="Trial72Hours" && p.Price==0 &&
                    p.ApprovedAt!=null && p.ApprovedAt<=s.ActivatedAt && p.ApprovedByAdminUserId!=null &&
                    (p.PlanStatus=="Approved" || p.PlanStatus=="Retired") &&
                    p.EffectiveFrom<=s.ActivatedAt && (p.EffectiveTo==null || p.EffectiveTo>s.ActivatedAt))));

    public static async Task<bool> AiEligibleAsync(NafasDbContext db,int id) =>
        await TrialAccessAsync(db,id,DateTime.UtcNow) || await TrustedPaidAsync(db,id,"Personal",DateTime.UtcNow);
}
public static class SubscriptionDisplayOperations
{
    public static async Task<object> ReadAsync(NafasDbContext db,int id,string type)
    {
        var now=DateTime.UtcNow;
        var plans=await db.SubscriptionPlans.AsNoTracking().Where(p=>p.PlanCode!="PersonalTrial" && p.SubscriptionType==type && p.PlanStatus=="Approved" &&
            p.ApprovedAt!=null && p.ApprovedByAdminUserId!=null && p.EffectiveFrom<=now && (p.EffectiveTo==null||p.EffectiveTo>now))
            .Select(p=>new {p.PlanId,p.PlanCode,p.PlanVersion,p.BillingPeriodCode,p.Price,p.CurrencyCode}).ToListAsync();
        var current=await db.Subscriptions.AsNoTracking().Where(s=>s.UserId==id && s.SubscriptionType==type)
            .OrderByDescending(s=>s.CreatedAt).ThenByDescending(s=>s.SubscriptionId)
            .Select(s=>new {s.SubscriptionStatus,s.ValidFrom,s.ValidTo,s.TrialEndsAt}).FirstOrDefaultAsync();
        var trial=type=="Personal" ? await db.Subscriptions.AsNoTracking().Where(s=>s.UserId==id && s.TrialEndsAt!=null)
            .OrderByDescending(s=>s.SubscriptionId).Select(s=>new {s.ValidFrom,s.TrialEndsAt,s.SubscriptionStatus}).FirstOrDefaultAsync() : null;
        bool configured=type=="Personal" && await db.SubscriptionPlans.AsNoTracking().AnyAsync(p=>p.PlanCode=="PersonalTrial" &&
            p.SubscriptionType=="Personal" && p.BillingPeriodCode=="Trial72Hours" && p.Price==0 && p.PlanStatus=="Approved" &&
            p.ApprovedAt!=null && p.ApprovedAt<=now && p.ApprovedByAdminUserId!=null && p.EffectiveFrom<=now && (p.EffectiveTo==null||p.EffectiveTo>now));
        bool eligible=type=="Personal" && await PersonalFinanceOperations.TrialEligibleAsync(db,id);
        bool activeTrial=type=="Personal" && await PersonalFinanceOperations.TrialAccessAsync(db,id,now);
        return new {plans,current,trial,activeTrial,trialEligible=eligible,trialActivationAvailable=eligible && configured,
            paidAccess=await PersonalFinanceOperations.TrustedPaidAsync(db,id,type,now)};
    }
}


