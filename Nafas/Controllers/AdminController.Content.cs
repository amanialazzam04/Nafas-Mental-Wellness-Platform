using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Nafas.Models;
using Nafas.Data;
namespace Nafas.Controllers;
public partial class AdminController
{
    private void ContentAudit(int actor,string action,string type,long id,string? reason=null) =>
        _db.AuditLogs.Add(new(){ActorUserId=actor,ActionCode=action,EntityType=type,EntityId=id.ToString(),Reason=reason,OccurredAt=DateTime.UtcNow});
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ContentManagement(string? type,string? language,string? status,string? search)
    {
        var q=_db.ManagedContents.AsNoTracking();
        if(!string.IsNullOrEmpty(type)) {
            var prefix=GuideContentPolicy.Prefix(type);
            q=prefix is null ? q.Where(x=>x.ContentType==type && !x.ContentKey.StartsWith("ng."))
                : q.Where(x=>x.ContentType=="Article" && x.ContentKey.StartsWith(prefix));
        }
        if(!string.IsNullOrEmpty(language)) q=q.Where(x=>x.LanguageCode==language);
        if(!string.IsNullOrEmpty(status)) q=q.Where(x=>x.Status==status);
        if(!string.IsNullOrWhiteSpace(search)) q=q.Where(x=>x.Title.Contains(search));
        ViewBag.History=await _db.AuditLogs.AsNoTracking().Where(a=>a.EntityType=="ManagedContent")
            .OrderByDescending(a=>a.OccurredAt).Take(100).Select(a=>new ContentHistoryRow(a.EntityId,a.ActionCode,a.OccurredAt)).ToListAsync();
        return View(await q.OrderByDescending(x=>x.CreatedAt).Take(200).ToListAsync());
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveContent(long? id,string key,string type,string language,string title,string body)
    {
        if(!TryGetActorId(out var actor)) return Challenge();
        if(!GuideContentPolicy.Prepare(ref key, ref type)) return BadRequest();
        string[] types=["Article","Academy","WellnessTip","ActivityGuide","FamilyGuide"];
        if(string.IsNullOrWhiteSpace(key)||key.Length>80||!types.Contains(type)||language is not ("ar" or "en")||
           string.IsNullOrWhiteSpace(title)||title.Length>200||string.IsNullOrWhiteSpace(body)||body.Length>50000)
            return BadRequest();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        ManagedContent? item;
        if(id.HasValue) {
            item=await _db.ManagedContents.SingleOrDefaultAsync(x=>x.ContentId==id && x.Status=="Draft");
            if(item is null || item.ContentKey!=key || item.LanguageCode!=language || item.ContentType!=type) return NotFound();
            item.UpdatedAt=DateTime.UtcNow; item.UpdatedByAdminUserId=actor;
        } else {
            int version=(await _db.ManagedContents.Where(x=>x.ContentKey==key && x.LanguageCode==language).MaxAsync(x=>(int?)x.Version)??0)+1;
            item=new(){ContentKey=key,Version=version,ContentType=type,LanguageCode=language,CreatedByAdminUserId=actor,CreatedAt=DateTime.UtcNow};
            _db.ManagedContents.Add(item);
        }
        item.Title=title.Trim();item.Body=body.Trim();
        await _db.SaveChangesAsync();ContentAudit(actor,"content.draft.saved","ManagedContent",item.ContentId);
        await _db.SaveChangesAsync();await tx.CommitAsync();return RedirectToAction(nameof(ContentManagement));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SetContentStatus(long id,string status)
    {
        if(!TryGetActorId(out var actor)) return Challenge();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item=await _db.ManagedContents.SingleOrDefaultAsync(x=>x.ContentId==id);
        if(item is null || !((item.Status=="Draft" && status=="Published") ||
           (item.Status is "Draft" or "Published" && status=="Archived"))) return BadRequest();
        if(status=="Published") {
            var prior=await _db.ManagedContents.Where(x=>x.ContentKey==item.ContentKey && x.LanguageCode==item.LanguageCode && x.Status=="Published").ToListAsync();
            foreach(var p in prior){p.Status="Archived";p.UpdatedAt=DateTime.UtcNow;p.UpdatedByAdminUserId=actor;ContentAudit(actor,"content.archived","ManagedContent",p.ContentId);}
            item.PublishedAt=DateTime.UtcNow;
        }
        item.Status=status;item.UpdatedAt=DateTime.UtcNow;item.UpdatedByAdminUserId=actor;
        ContentAudit(actor,"content."+status.ToLowerInvariant(),"ManagedContent",id);
        await _db.SaveChangesAsync();await tx.CommitAsync();return RedirectToAction(nameof(ContentManagement));
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> SupportCenter(string? status,long? ticketId)
    {
        var q=_db.SupportTickets.AsNoTracking();
        if(ticketId.HasValue)q=q.Where(t=>t.TicketId==ticketId);
        if(!string.IsNullOrEmpty(status))q=q.Where(x=>x.Status==status);
        ViewBag.Admins=await _db.Users.AsNoTracking().Where(u=>u.AccountStatus=="Active" && u.Role.RoleName=="Admin" &&
            u.AdminPermissionAssignmentAdminUsers.Any(a=>a.RevokedAt==null && a.Permission.PermissionCode=="support.manage"))
            .Select(u=>new {u.UserId,u.DisplayName}).ToListAsync();
        var tickets=await q.OrderByDescending(x=>x.CreatedAt).Take(200).ToListAsync();
        var ticketIds=tickets.Select(t=>t.TicketId.ToString()).ToArray();
        ViewBag.TicketHistory=await _db.AuditLogs.AsNoTracking().Where(a=>a.EntityType=="SupportTicket" && a.EntityId!=null && ticketIds.Contains(a.EntityId)).OrderByDescending(a=>a.OccurredAt).ThenByDescending(a=>a.AuditLogId).Select(a=>new {a.EntityId,a.ActionCode,a.OccurredAt,a.Reason,a.ActorUserId}).ToListAsync();
        return View(tickets);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTicket(long id,string status,int? assigned,string? resolution,string? expectedStatus)
    {
        if(!TryGetActorId(out var actor)) return Challenge();
        if(resolution?.Length>2000) return BadRequest();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await AdminOperations.CanAsync(_db,actor,"support.manage"))return Forbid();
        var t=(await _db.SupportTickets.FromSqlInterpolated($"SELECT * FROM dbo.SupportTickets WITH (UPDLOCK,HOLDLOCK) WHERE TicketID={id}").ToListAsync()).SingleOrDefault();
        if(t is null) return NotFound();
        if(expectedStatus!=t.Status) return Conflict();
        if(assigned.HasValue && !await AdminOperations.CanAsync(_db,assigned.Value,"support.manage")) return BadRequest();
        if(t.Status=="Closed" || !(status==t.Status || (t.Status,status) is ("Open","InReview") or ("InReview","Resolved") or ("Resolved","Closed"))) return BadRequest();
        if(status is "Resolved" or "Closed" && string.IsNullOrWhiteSpace(resolution)) return BadRequest();
        var previous=t.Status;
        t.Status=status;t.AssignedAdminUserId=assigned;t.Resolution=resolution?.Trim();
        if(previous!=status)await NotificationOperations.AddActiveOperationNoticeAsync(_db,t.UserId,t.TicketId,status switch {"InReview"=>"support.in-review","Resolved"=>"support.resolved","Closed"=>"support.closed",_=>throw new InvalidOperationException()},DateTime.UtcNow,true);
        if(status=="Closed")t.ClosedAt=DateTime.UtcNow;
        ContentAudit(actor,"ticket."+status,"SupportTicket",id,"PreviousStatus="+previous+"; AssignedAdminID="+(assigned?.ToString()??"none"));
        await _db.SaveChangesAsync();await tx.CommitAsync();return RedirectToAction(nameof(SupportCenter));
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ReportsModeration(string? status,long? reportId)
    {
        var q=_db.ModerationReports.AsNoTracking().Where(x=>x.ReportedEntityType=="SupportGroup" || x.ReportedEntityType=="TherapistMessage");
        if(reportId.HasValue)q=q.Where(r=>r.ModerationReportId==reportId);
        if(!string.IsNullOrEmpty(status))q=q.Where(x=>x.Status==status);
        var reports=await q.OrderByDescending(x=>x.CreatedAt).Take(200).ToListAsync();
        var ids=reports.Select(r=>r.ModerationReportId.ToString()).ToArray();
        ViewBag.ReviewHistory=await _db.AuditLogs.AsNoTracking().Where(a=>a.EntityType=="ModerationReport" && a.EntityId!=null && ids.Contains(a.EntityId)).OrderByDescending(a=>a.OccurredAt).ThenByDescending(a=>a.AuditLogId).Select(a=>new {a.EntityId,a.ActionCode,a.OccurredAt,a.Reason}).ToListAsync();
        return View(reports);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewReport(long id,string status,string reason,string? expectedStatus)
    {
        if(!TryGetActorId(out var actor)) return Challenge();
        if(string.IsNullOrWhiteSpace(reason)||reason.Trim().Length>960)return BadRequest();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if(!await AdminOperations.CanAsync(_db,actor,"moderation.manage"))return Forbid();
        var r=(await _db.ModerationReports.FromSqlInterpolated($"SELECT * FROM dbo.ModerationReports WITH (UPDLOCK,HOLDLOCK) WHERE ModerationReportID={id}").ToListAsync()).SingleOrDefault();
        if(r is null || r.ReportedEntityType is not ("SupportGroup" or "TherapistMessage")) return NotFound();
        if(expectedStatus!=r.Status) return Conflict();
        if(!((r.Status=="Pending" && status is "InReview" or "Resolved" or "Dismissed") || (r.Status=="InReview" && status is "Resolved" or "Dismissed")))return BadRequest();
        r.Status=status;r.ReviewReason=reason.Trim();r.ReviewedByAdminUserId=actor;r.ReviewedAt=DateTime.UtcNow;
        if(status is "Resolved" or "Dismissed")await NotificationOperations.AddActiveOperationNoticeAsync(_db,r.ReporterUserId,r.ModerationReportId,status=="Resolved"?"moderation.resolved":"moderation.dismissed",DateTime.UtcNow,false);
        // Record the administrative reason; reviewers must exclude private content.
        ContentAudit(actor,"moderation."+status,"ModerationReport",id,"PreviousStatus="+expectedStatus+"; Reason="+reason.Trim());
        await _db.SaveChangesAsync();await tx.CommitAsync();return RedirectToAction(nameof(ReportsModeration));
    }

    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ReportedMessage(long reportId)
    {
        if(!TryGetActorId(out var admin))return Challenge();
        var message=await MessageReportOperations.ReadReportedAsync(_db,admin,reportId);
        return message is null?NotFound():View(message);
    }
}
public sealed record ContentHistoryRow(string? EntityId,string ActionCode,DateTime OccurredAt);
