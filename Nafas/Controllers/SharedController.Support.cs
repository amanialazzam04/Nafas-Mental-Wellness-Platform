using System.Security.Claims;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;
namespace Nafas.Controllers;
public partial class SharedController
{
    private readonly NafasDbContext _db;
    public SharedController(NafasDbContext db){_db=db;}
    private static readonly string[] Categories=["General Assistance","Account Issues","Subscription Issues","Payment Issues","Refund Requests","Session Issues","Technical Problems","Complaints","Account Appeals","Privacy Requests","Data Export Requests","Account Deletion Requests"];
    private async Task<int?> ActiveId(){
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id))return null;
        return await _db.Users.AnyAsync(u=>u.UserId==id && u.AccountStatus=="Active")?id:null;
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Published(string audience,string language){
        if(audience is not ("Personal" or "Family") || language is not ("ar" or "en"))return BadRequest();
        string[] types=audience=="Family"?["Article","Academy","WellnessTip","ActivityGuide","FamilyGuide"]:["Article","Academy","WellnessTip","ActivityGuide"];
        return Json(await _db.ManagedContents.AsNoTracking().Where(c=>c.Status=="Published" && c.LanguageCode==language && !c.ContentKey.StartsWith("ng.") && types.Contains(c.ContentType))
            .OrderByDescending(c=>c.PublishedAt).Select(c=>new{c.Title,c.Body,c.ContentType}).Take(100).ToListAsync());
    }
    [Authorize,HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> TicketNotice(long ticketId){
        var id=await ActiveId();if(id is null)return Forbid();
        var ticket=await _db.SupportTickets.AsNoTracking().Where(t=>t.TicketId==ticketId && t.UserId==id)
            .Select(t=>new{t.TicketId,t.Subject,t.Status,t.Resolution}).SingleOrDefaultAsync();
        return ticket is null?NotFound():View("~/Views/Shared/OperationNotice.cshtml",new OperationNoticeViewModel("Support ticket / طلب الدعم",ticket.TicketId.ToString(),ticket.Status,ticket.Subject,ticket.Resolution));
    }
    [Authorize,HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ReportNotice(long reportId){
        var id=await ActiveId();if(id is null)return Forbid();
        var report=await _db.ModerationReports.AsNoTracking().Where(r=>r.ModerationReportId==reportId && r.ReporterUserId==id)
            .Select(r=>new{r.ModerationReportId,r.Status,r.CreatedAt}).SingleOrDefaultAsync();
        return report is null?NotFound():View("~/Views/Shared/OperationNotice.cshtml",new OperationNoticeViewModel("Report / البلاغ",report.ModerationReportId.ToString(),report.Status,null,null));
    }
    [Authorize,HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> MyTickets(){
        var id=await ActiveId();if(id is null)return Forbid();
        return Json(await _db.SupportTickets.AsNoTracking().Where(t=>t.UserId==id).OrderByDescending(t=>t.CreatedAt)
            .Select(t=>new{t.TicketId,t.Subject,t.Category,t.Status,t.Resolution,t.CreatedAt,t.ClosedAt}).ToListAsync());
    }
    [Authorize,HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitTicket(string subject,string description,string category){
        var id=await ActiveId();if(id is null)return Forbid();
        if(string.IsNullOrWhiteSpace(subject)||subject.Length>200||string.IsNullOrWhiteSpace(description)||description.Length>3000||!Categories.Contains(category))return BadRequest();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await _db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id.Value} AND AccountStatus=N'Active'").SingleOrDefaultAsync();
        if(!await _db.Users.AnyAsync(u=>u.UserId==id && u.AccountStatus=="Active"))return Forbid();
        if(await _db.SupportTickets.AnyAsync(t=>t.UserId==id && t.Subject==subject.Trim() && t.Description==description.Trim() && t.Category==category && t.Status!="Closed"))return Conflict();
        var ticket=new SupportTicket{UserId=id.Value,Subject=subject.Trim(),Description=description.Trim(),Category=category,CreatedAt=DateTime.UtcNow};
        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync();
        await NotificationOperations.NotifyAdminsAsync(_db,"support.manage",ticket.TicketId,"support.created",DateTime.UtcNow);
        await _db.SaveChangesAsync();await tx.CommitAsync();return Ok();
    }
    [Authorize(Roles="Personal User"),HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ReportableGroups(){
        var id=await ActiveId();if(id is null)return Forbid();
        return Json(await _db.SupportGroupMemberships.AsNoTracking().Where(m=>m.PersonalUserId==id && m.MembershipEndAt==null && m.SupportGroup.GroupStatus=="Active").Select(m=>new {m.SupportGroupId,m.SupportGroup.GroupName}).ToListAsync());
    }
    [Authorize(Roles="Personal User"),HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportGroup(int groupId,string reason){
        var id=await ActiveId();if(id is null)return Forbid();
        if(string.IsNullOrWhiteSpace(reason)||reason.Length>1000)return BadRequest();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await _db.Database.SqlQuery<int>($"SELECT UserID AS Value FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE UserID={id.Value}").SingleAsync();
        if(!await _db.Users.AnyAsync(u=>u.UserId==id && u.AccountStatus=="Active" && u.Role.RoleName=="Personal User"))return Forbid();
        if(!await _db.SupportGroupMemberships.AnyAsync(m=>m.SupportGroupId==groupId && m.PersonalUserId==id && m.MembershipEndAt==null && m.SupportGroup.GroupStatus=="Active"))return NotFound();
        string key=groupId.ToString();
        if(await _db.ModerationReports.AnyAsync(r=>r.ReporterUserId==id && r.ReportedEntityType=="SupportGroup" && r.ReportedEntityId==key && (r.Status=="Pending"||r.Status=="InReview")))return Conflict();
        var report=new ModerationReport{ReporterUserId=id.Value,ReportedEntityType="SupportGroup",ReportedEntityId=key,Reason=reason.Trim(),CreatedAt=DateTime.UtcNow};
        _db.ModerationReports.Add(report);
        await _db.SaveChangesAsync();
        await NotificationOperations.NotifyAdminsAsync(_db,"moderation.manage",report.ModerationReportId,"moderation.created",DateTime.UtcNow);
        await _db.SaveChangesAsync();await tx.CommitAsync();return Ok();
    }

    [Authorize(Roles="Personal User,Therapist"),HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportMessage(long messageId,string? reason,bool confirmed)
    {
        var id=await ActiveId();if(id is null)return Forbid();
        if(messageId<=0 || !confirmed || string.IsNullOrWhiteSpace(reason) || reason.Trim().Length>1000)return BadRequest();
        return await MessageReportOperations.ReportAsync(_db,id.Value,messageId,reason,confirmed)?Ok():Conflict();
    }
}

public sealed record OperationNoticeViewModel(string Title,string Reference,string Status,string? Subject,string? Resolution);
