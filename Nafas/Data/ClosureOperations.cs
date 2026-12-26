using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;
namespace Nafas.Data;

public static class ClosureOperations
{
    private static Task<DateTime> Now(NafasDbContext db) => db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
    private static Task<int> LockGroup(NafasDbContext db,int id) => db.Database.SqlQuery<int>($"SELECT GroupSessionID AS Value FROM dbo.GroupSessions WITH(UPDLOCK,HOLDLOCK) WHERE GroupSessionID={id}").FirstOrDefaultAsync();
    public static async Task<bool> GroupDecision(NafasDbContext db,int therapist,int id,string decision,string? reason)
    {
        if(decision is not ("Completed" or "Cancelled") || (decision=="Cancelled" && (string.IsNullOrWhiteSpace(reason)||reason.Length>1000))) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(await LockGroup(db,id)==0 || await TherapistPricingOperations.ApprovedApplicationAsync(db,therapist) is null) return false;
        var g=await db.GroupSessions.AsNoTracking().SingleAsync(x=>x.GroupSessionId==id);
        var now=await Now(db);
        if(g.TherapistUserId!=therapist || g.PublicationStatus!="Approved" || g.LifecycleStatus!="Open" ||
           (decision=="Completed" && !ClosureTimePolicy.CanComplete(g.EndsAt,new DateTimeOffset(DateTime.SpecifyKind(now,DateTimeKind.Utc))))) return false;
        // Lifecycle insert trigger sets the current state.
        db.GroupSessionLifecycleHistories.Add(new(){GroupSessionId=id,ActorUserId=therapist,Decision=decision,Reason=reason?.Trim(),ChangedAt=now});
        await db.SaveChangesAsync();
        if(decision=="Cancelled" && g.StartsAt.UtcDateTime>now)
        {
            var rows=await db.GroupSessionParticipations.Where(p=>p.GroupSessionId==id &&
                (p.Status=="Requested"||p.Status=="Waitlisted"||p.Status=="Reserved")).ToListAsync();
            foreach(var row in rows)
            {
                var old=row.Status;
                var payment=await db.Payments.SingleOrDefaultAsync(p=>p.GroupParticipationId==row.ParticipationId && p.Status=="Verified");
                if(payment!=null && DemoPaymentOperations.IsDemoDatabase(db) && payment.ProviderReference!=null &&
                    payment.ProviderReference.StartsWith("DEMO-") && payment.VerifiedAt!=null &&
                    await db.AuditLogs.AnyAsync(a=>a.EntityType=="Payment" && a.EntityId==payment.PaymentId.ToString() &&
                    a.ActorUserId==payment.PayingUserId && a.ActionCode=="payment.demo.verified") &&
                    !await db.Refunds.AnyAsync(r=>r.PaymentId==payment.PaymentId && r.Status!="Rejected"))
                {
                    db.Refunds.Add(new(){PaymentId=payment.PaymentId,RequestedByUserId=therapist,Amount=payment.Amount,
                        Percentage=100,Reason=reason!.Trim(),Status="Pending",CreatedAt=now});
                }
                var pending=await db.Payments.Where(p=>p.GroupParticipationId==row.ParticipationId && p.Status=="Pending").ToListAsync();
                foreach(var p in pending) p.Status="Cancelled";
                row.Status="Cancelled";
                await db.SaveChangesAsync();
                TherapistCompletionOperations.History(db,row.ParticipationId,old,"Cancelled",therapist,now,"TherapistCancellation");
                TherapistCompletionOperations.GroupNotice(db,row.PersonalUserId,id,row.ParticipationId,"group.lifecycle.cancelled",now);
            }
        }
        if(decision=="Cancelled" && g.StartsAt.UtcDateTime<=now)
        {
            db.AuditLogs.Add(new(){ActorUserId=therapist,ActionCode="group.cancel.finance-review",EntityType="GroupSession",EntityId=id.ToString(),OccurredAt=now});
            var recipients=await db.GroupSessionParticipations.Where(p=>p.GroupSessionId==id &&
                (p.Status=="Requested"||p.Status=="Waitlisted"||p.Status=="Reserved"))
                .Select(p=>new {p.PersonalUserId,p.ParticipationId}).ToListAsync();
            foreach(var p in recipients) TherapistCompletionOperations.GroupNotice(db,p.PersonalUserId,id,p.ParticipationId,"group.lifecycle.cancelled",now);
        }
        db.AuditLogs.Add(new(){ActorUserId=therapist,ActionCode="group.lifecycle."+decision.ToLowerInvariant(),EntityType="GroupSession",EntityId=id.ToString(),OccurredAt=now});
        await db.SaveChangesAsync();await tx.CommitAsync();return true;
    }

    public static async Task<bool> CancelGroupParticipation(NafasDbContext db,int user,int groupId,int participation,string reason)
    {
        if(string.IsNullOrWhiteSpace(reason)||reason.Length>1000) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(await LockGroup(db,groupId)==0 || !await db.Users.AnyAsync(u=>u.UserId==user && u.AccountStatus=="Active" && u.Role.RoleName=="Personal User")) return false;
        var g=await db.GroupSessions.AsNoTracking().SingleAsync(x=>x.GroupSessionId==groupId);
        var p=await db.GroupSessionParticipations.SingleOrDefaultAsync(x=>x.ParticipationId==participation && x.GroupSessionId==groupId && x.PersonalUserId==user);
        var now=await Now(db);
        if(g.LifecycleStatus!="Open" || p is null || p.Status is not ("Requested" or "Waitlisted" or "Reserved")) return false;
        var payment=await db.Payments.SingleOrDefaultAsync(x=>x.GroupParticipationId==participation && x.Status=="Verified");
        if(payment!=null && !DemoPaymentOperations.IsDemoDatabase(db)) return false;
        if(payment!=null && (payment.ProviderReference==null || !payment.ProviderReference.StartsWith("DEMO-") ||
            !await db.AuditLogs.AnyAsync(a=>a.EntityType=="Payment" && a.EntityId==payment.PaymentId.ToString() && a.ActorUserId==user && a.ActionCode=="payment.demo.verified") ||
            await db.Refunds.AnyAsync(r=>r.PaymentId==payment.PaymentId && r.Status!="Rejected"))) return false;
        if(payment!=null && g.StartsAt.UtcDateTime>now)
        {
            decimal percent=ClosureTimePolicy.UserRefundPercentage(g.StartsAt,new DateTimeOffset(DateTime.SpecifyKind(now,DateTimeKind.Utc)))!.Value;
            db.Refunds.Add(new(){PaymentId=payment.PaymentId,RequestedByUserId=user,Amount=Math.Round(payment.Amount*percent/100m,3,MidpointRounding.AwayFromZero),Percentage=percent,Reason=reason.Trim(),Status="Pending",CreatedAt=now});
        }
        foreach(var pending in await db.Payments.Where(x=>x.GroupParticipationId==participation && x.Status=="Pending").ToListAsync())
            pending.Status="Cancelled";
        string old=p.Status;p.Status="Cancelled";await db.SaveChangesAsync();
        TherapistCompletionOperations.History(db,participation,old,"Cancelled",user,now);
        TherapistCompletionOperations.GroupNotice(db,user,groupId,participation,"group.participation.cancelled",now);
        db.AuditLogs.Add(new(){ActorUserId=user,ActionCode="group.participation.cancelled",EntityType="GroupSessionParticipation",EntityId=participation.ToString(),OccurredAt=now});
        await db.SaveChangesAsync();await tx.CommitAsync();return true;
    }

    public static async Task<bool> ProposeReplacement(NafasDbContext db,int therapist,int requestId,DateTime? local)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r=await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(x=>x.ConsultationRequestId==requestId);
        if(r is null || r.TherapistUserId!=therapist || !await ConsultationOperations.CanProgressForCareAsync(db,r)) return false;
        await AppointmentOperations.LockUser(db,therapist);await AppointmentOperations.LockUser(db,r.PersonalUserId??r.RequesterUserId);
        var s=await db.TherapistSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.ConsultationRequestId==requestId && x.SessionStatus=="Scheduled");
        var start=ConsultationOperations.PreferredTime(local,DateTimeOffset.UtcNow);
        if(s?.AppointmentProposalId is null || s.SessionStartAt<=DateTimeOffset.UtcNow || start is null || r.DurationMinutesSnapshot is not >0 ||
           await TherapistPricingOperations.ApprovedApplicationAsync(db,therapist) is null) return false;
        var end=start.Value.AddMinutes(r.DurationMinutesSnapshot.Value);
        if(!await db.TherapistAvailabilityWindows.AnyAsync(w=>w.TherapistUserId==therapist && w.StartsAt<=start && w.EndsAt>=end)) return false;
        int beneficiary=r.PersonalUserId??r.RequesterUserId;
        if(await db.TherapistSessions.AnyAsync(x=>x.TherapistSessionId!=s.TherapistSessionId && x.SessionStatus=="Scheduled" &&
           x.SessionStartAt<end && x.SessionEndAt>start && (x.ConsultationRequest.TherapistUserId==therapist ||
           (x.ConsultationRequest.PersonalUserId??x.ConsultationRequest.RequesterUserId)==beneficiary))) return false;
        db.AppointmentProposals.Add(new(){ConsultationRequestId=requestId,TherapistUserId=therapist,ReplacesSessionId=s.TherapistSessionId,StartsAt=start.Value,EndsAt=end,CreatedAt=await Now(db)});
        NotificationOperations.AddConsultationUpdate(db,r.PersonalUserId??r.RequesterUserId,requestId,await Now(db),"appointment.proposed");
        await db.SaveChangesAsync();await tx.CommitAsync();return true;
    }

    public static async Task<bool> DecideReplacement(NafasDbContext db,int actor,int requestId,long proposal,string decision)
    {
        if(decision is not ("Approved" or "Rejected" or "Withdrawn")) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r=await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(x=>x.ConsultationRequestId==requestId);
        if(r is null || (r.PersonalUserId??r.RequesterUserId)!=actor || !await ConsultationOperations.CanProgressForCareAsync(db,r)) return false;
        await AppointmentOperations.LockUser(db,r.TherapistUserId);await AppointmentOperations.LockUser(db,actor);
        var s=await db.TherapistSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.ConsultationRequestId==requestId && x.SessionStatus=="Scheduled");
        var p=await db.AppointmentProposals.SingleOrDefaultAsync(x=>x.ProposalId==proposal && x.ConsultationRequestId==requestId);
        if(s?.AppointmentProposalId is null || p?.ReplacesSessionId!=s.TherapistSessionId || s.SessionStartAt<=DateTimeOffset.UtcNow ||
           p.StartsAt<=DateTimeOffset.UtcNow || await db.AppointmentProposals.AnyAsync(x=>x.ConsultationRequestId==requestId && x.ProposalId>proposal)) return false;
        db.AppointmentDecisionHistories.Add(new(){ProposalId=proposal,ActorUserId=actor,Decision=decision,ChangedAt=await Now(db)});
        await db.SaveChangesAsync();await tx.CommitAsync();return true;
    }

    public static async Task<bool> ApplyReplacement(NafasDbContext db,int actor,int requestId,long proposal,bool demo)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r=await db.ConsultationRequests.AsNoTracking().SingleOrDefaultAsync(x=>x.ConsultationRequestId==requestId);
        if(r is null || (actor!=r.TherapistUserId && actor!=(r.PersonalUserId??r.RequesterUserId)) || !await ConsultationOperations.CanProgressForCareAsync(db,r)) return false;
        int beneficiary=r.PersonalUserId??r.RequesterUserId;
        await AppointmentOperations.LockUser(db,r.TherapistUserId);await AppointmentOperations.LockUser(db,beneficiary);
        var s=await db.TherapistSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.ConsultationRequestId==requestId && x.SessionStatus=="Scheduled");
        var p=await db.AppointmentProposals.SingleOrDefaultAsync(x=>x.ProposalId==proposal && x.ConsultationRequestId==requestId);
        if(s?.AppointmentProposalId is not long previous || previous==proposal || p?.ReplacesSessionId!=s.TherapistSessionId || s.SessionStartAt<=DateTimeOffset.UtcNow ||
           p.StartsAt<=DateTimeOffset.UtcNow || p.EndsAt-p.StartsAt!=s.SessionEndAt-s.SessionStartAt ||
           await db.AppointmentProposals.AnyAsync(x=>x.ConsultationRequestId==requestId && x.ProposalId>proposal) ||
           await db.AppointmentDecisionHistories.Where(x=>x.ProposalId==proposal && x.ActorUserId==beneficiary).OrderByDescending(x=>x.DecisionId).Select(x=>x.Decision).FirstOrDefaultAsync()!="Approved" ||
           !demo || !DemoPaymentOperations.IsDemoDatabase(db)) return false;
        if (!await db.TherapistAvailabilityWindows.AnyAsync(w=>w.TherapistUserId==r.TherapistUserId &&
            w.StartsAt<=p.StartsAt && w.EndsAt>=p.EndsAt) ||
            await db.TherapistSessions.AnyAsync(x=>x.TherapistSessionId!=s.TherapistSessionId && x.SessionStatus=="Scheduled" &&
                x.SessionStartAt<p.EndsAt && x.SessionEndAt>p.StartsAt &&
                (x.ConsultationRequest.TherapistUserId==r.TherapistUserId ||
                 (x.ConsultationRequest.PersonalUserId??x.ConsultationRequest.RequesterUserId)==beneficiary))) return false;
        if(!await db.Payments.AnyAsync(x=>x.ConsultationRequestId==requestId && x.PayingUserId==r.RequesterUserId && x.Status=="Verified" &&
            x.Amount==r.PriceAmountSnapshot && x.Currency==r.PriceCurrencySnapshot && x.ProviderReference!=null && x.ProviderReference.StartsWith("DEMO-") &&
            db.AuditLogs.Any(a=>a.EntityType=="Payment" && a.EntityId==x.PaymentId.ToString() && a.ActorUserId==x.PayingUserId && a.ActionCode=="payment.demo.verified") &&
            !db.Refunds.Any(f=>f.PaymentId==x.PaymentId && (f.Status=="Pending"||f.Status=="Approved"||f.Status=="Completed")))) return false;
        db.TherapistSessionRescheduleHistories.Add(new(){SessionId=s.TherapistSessionId,PreviousProposalId=previous,ReplacementProposalId=proposal,ChangedAt=await Now(db)});
        await db.SaveChangesAsync();await tx.CommitAsync();return true;
    }
}


