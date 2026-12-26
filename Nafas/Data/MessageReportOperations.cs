using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;
namespace Nafas.Data;

public static class MessageReportOperations
{
    public static async Task<bool> ReportAsync(NafasDbContext db,int actor,long messageId,string? reason,bool confirmed)
    {
        if(!confirmed || string.IsNullOrWhiteSpace(reason) || reason.Trim().Length>1000)return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={actor}").SingleOrDefaultAsync();
        var since=DateTime.UtcNow.AddHours(-24);
        if(await db.ModerationReports.CountAsync(r=>r.ReporterUserId==actor && r.ReportedEntityType=="TherapistMessage" && r.CreatedAt>=since)>=5)return false;
        var row=await (from m in db.TherapistMessages.AsNoTracking()
            join c in db.TherapistConversations on m.ConversationId equals c.ConversationId
            join a in db.TherapistAssignments on c.AssignmentId equals a.AssignmentId
            where m.MessageId==messageId && c.ClosedAt==null && a.Status=="Active" && a.EndedAt==null &&
                ((a.PersonalUserId==actor && m.SenderUserId==a.TherapistUserId) ||
                 (a.TherapistUserId==actor && m.SenderUserId==a.PersonalUserId)) &&
                db.Users.Any(u=>u.UserId==a.PersonalUserId && u.AccountStatus=="Active" && u.Role.RoleName=="Personal User") &&
                db.Users.Any(u=>u.UserId==a.TherapistUserId && u.AccountStatus=="Active" && u.Role.RoleName=="Therapist")
            select new {a.TherapistUserId}).SingleOrDefaultAsync();
        if(row is null || await TherapistPricingOperations.ApprovedApplicationAsync(db,row.TherapistUserId) is null ||
            await db.ModerationReports.AnyAsync(r=>r.ReporterUserId==actor && r.ReportedTherapistMessageId==messageId))return false;
        var now=DateTime.UtcNow;
        var report=new ModerationReport{ReporterUserId=actor,ReportedEntityType="TherapistMessage",
            ReportedEntityId=messageId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ReportedTherapistMessageId=messageId,DisclosureConfirmedAt=now,Reason=reason.Trim(),CreatedAt=now};
        db.ModerationReports.Add(report);await db.SaveChangesAsync();
        await NotificationOperations.NotifyAdminsAsync(db,"moderation.manage",report.ModerationReportId,"moderation.created",now);
        await db.SaveChangesAsync();await tx.CommitAsync();return true;
    }

    public static async Task<string?> ReadReportedAsync(NafasDbContext db,int admin,long reportId)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await AdminOperations.CanAsync(db,admin,"moderation.manage"))return null;
        var evidence=await (from r in db.ModerationReports.AsNoTracking()
            join m in db.TherapistMessages on r.ReportedTherapistMessageId equals (long?)m.MessageId
            join c in db.TherapistConversations on m.ConversationId equals c.ConversationId
            join a in db.TherapistAssignments on c.AssignmentId equals a.AssignmentId
            where r.ModerationReportId==reportId && r.ReportedEntityType=="TherapistMessage" && r.DisclosureConfirmedAt!=null && c.ClosedAt==null && a.Status=="Active" && a.EndedAt==null &&
                ((r.ReporterUserId==a.PersonalUserId && m.SenderUserId==a.TherapistUserId) ||
                 (r.ReporterUserId==a.TherapistUserId && m.SenderUserId==a.PersonalUserId))
            select new {m.MessageId,m.MessageText}).SingleOrDefaultAsync();
        if(evidence is null)return null;
        db.AuditLogs.Add(new(){ActorUserId=admin,ActionCode="moderation.message.access",
            EntityType="ModerationReport",EntityId=reportId.ToString(),
            Reason="TherapistMessageID="+evidence.MessageId,OccurredAt=DateTime.UtcNow});
        await db.SaveChangesAsync();await tx.CommitAsync();
        return evidence.MessageText;
    }
}
