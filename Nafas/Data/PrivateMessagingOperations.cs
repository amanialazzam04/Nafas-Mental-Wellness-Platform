using System.Data;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;
namespace Nafas.Data;

public static class PrivateMessagingOperations
{
    // Explicit read receipts use the existing append-only audit store; no message content is logged.
    public static async Task<bool> MarkReadAsync(NafasDbContext db, int assignment, int user, long message)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await TherapistPricingOperations.LockUserAsync(db, user) == 0) return false;
        var a = await AccessAsync(db, assignment, user, false);
        if (a is null || !await (from m in db.TherapistMessages
            join c in db.TherapistConversations on m.ConversationId equals c.ConversationId
            where m.MessageId == message && c.AssignmentId == assignment && m.SenderUserId != user
            select m.MessageId).AnyAsync()) return false;
        string id = message.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (!await db.AuditLogs.AnyAsync(x => x.ActorUserId == user && x.ActionCode == "private.message.read" &&
            x.EntityType == "TherapistMessage" && x.EntityId == id))
        {
            db.AuditLogs.Add(new AuditLog { ActorUserId = user, ActionCode = "private.message.read",
                EntityType = "TherapistMessage", EntityId = id, OccurredAt = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return true;
    }

    public static async Task<List<long>> ReadReceiptsAsync(NafasDbContext db, int assignment, int user)
    {
        if (await AccessAsync(db, assignment, user, false) is null) return [];
        var ids = await (from m in db.TherapistMessages
            join c in db.TherapistConversations on m.ConversationId equals c.ConversationId
            where c.AssignmentId == assignment select m.MessageId).ToListAsync();
        var keys = ids.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
        var read = await db.AuditLogs.Where(x => x.ActionCode == "private.message.read" && x.EntityType == "TherapistMessage" &&
            x.EntityId != null && keys.Contains(x.EntityId)).Select(x => x.EntityId!).ToListAsync();
        return read.Select(long.Parse).ToList();
    }
    public static async Task<TherapistAssignment?> AccessAsync(NafasDbContext db,int assignment,int user,bool sending)
    {
        var a=await db.TherapistAssignments.AsNoTracking().SingleOrDefaultAsync(x=>x.AssignmentId==assignment);
        if(a is null || (a.PersonalUserId!=user && a.TherapistUserId!=user)) return null;
        if(!await db.Users.AnyAsync(u=>u.UserId==user && u.AccountStatus=="Active" &&
            ((u.UserId==a.PersonalUserId && u.Role.RoleName=="Personal User") || (u.UserId==a.TherapistUserId && u.Role.RoleName=="Therapist")))) return null;
        if(user==a.TherapistUserId && await TherapistPricingOperations.ApprovedApplicationAsync(db,user) is null) return null;
        if(sending && (a.Status!="Active" || a.EndedAt!=null ||
            !await db.Users.AnyAsync(u=>u.UserId==a.PersonalUserId && u.AccountStatus=="Active" && u.Role.RoleName=="Personal User") ||
            await TherapistPricingOperations.ApprovedApplicationAsync(db,a.TherapistUserId) is null)) return null;
        return a;
    }
    public static async Task<bool> SendAsync(NafasDbContext db,int assignment,int user,string? text)
    {
        if(string.IsNullOrWhiteSpace(text)||text.Length>2000) return false;
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var locked=await db.Database.SqlQuery<int>($"SELECT AssignmentID AS Value FROM dbo.TherapistAssignments WITH (UPDLOCK,HOLDLOCK) WHERE AssignmentID={assignment}").ToListAsync();
        if(locked.Count==0 || await AccessAsync(db,assignment,user,true) is null) return false;
        var c=await db.TherapistConversations.SingleOrDefaultAsync(x=>x.AssignmentId==assignment);
        if(c is null) {c=new(){AssignmentId=assignment,CreatedAt=DateTime.UtcNow}; db.TherapistConversations.Add(c); await db.SaveChangesAsync();}
        if(c.ClosedAt!=null) return false;
        db.TherapistMessages.Add(new(){ConversationId=c.ConversationId,SenderUserId=user,MessageText=text.Trim(),SentAt=DateTime.UtcNow});
        await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
    }
}
