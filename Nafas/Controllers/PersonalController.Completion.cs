using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;
namespace Nafas.Controllers;
public partial class PersonalController
{
    [HttpGet, ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Preferences()
    {
        if(!TryGetAuthenticatedUserId(out var id)||!await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        return Json(await PersonalFinanceOperations.ReadAsync(_db,id));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePreferences(PersonalOnboardingViewModel model)
    {
        if(!TryGetAuthenticatedUserId(out var id)||!await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        return ModelState.IsValid && await PersonalFinanceOperations.SaveAsync(_db,id,model,false) ? Ok() : BadRequest();
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Contacts()
    {
        if(!TryGetAuthenticatedUserId(out var id)||!await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        return Json(await _db.TrustedContacts.AsNoTracking().Where(c=>c.OwnerUserId==id && c.IsActive)
            .Select(c=>new {c.TrustedContactId,c.ContactName,c.ContactEmail,c.ContactPhone,c.Relationship,c.ConsentStatus,c.ConsentConfirmedAt}).ToListAsync());
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveContact(long? contactId,string? name,string? email,string? phone,string? relationship)
    {
        if(!TryGetAuthenticatedUserId(out var id)||!await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        name=name?.Trim(); email=email?.Trim(); phone=phone?.Trim(); relationship=relationship?.Trim();
        if(string.IsNullOrWhiteSpace(name)||name.Length>100||string.IsNullOrWhiteSpace(relationship)||relationship.Length>60||
           (string.IsNullOrWhiteSpace(email)&&string.IsNullOrWhiteSpace(phone))||email?.Length>254||phone?.Length>30||
           (!string.IsNullOrEmpty(email)&&!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))||
           (!string.IsNullOrEmpty(phone)&&(!phone.All(c=>char.IsDigit(c)||c is '+' or '-' or ' ' or '(' or ')')||phone.Count(char.IsDigit)<6))) return BadRequest();
        TrustedContact? c;
        if(contactId.HasValue) { c=await _db.TrustedContacts.SingleOrDefaultAsync(x=>x.TrustedContactId==contactId && x.OwnerUserId==id && x.IsActive); if(c is null) return NotFound(); }
        else { c=new(){OwnerUserId=id,CreatedAt=DateTime.UtcNow}; _db.TrustedContacts.Add(c); }
        c.ContactName=name; c.ContactEmail=string.IsNullOrEmpty(email)?null:email; c.ContactPhone=string.IsNullOrEmpty(phone)?null:phone;
        c.Relationship=relationship; c.ConsentStatus="Unverified"; c.ConsentConfirmedAt=null; c.UpdatedAt=DateTime.UtcNow;
        await _db.SaveChangesAsync(); return Ok();
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveContact(long contactId)
    {
        if(!TryGetAuthenticatedUserId(out var id)||!await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        var c=await _db.TrustedContacts.SingleOrDefaultAsync(x=>x.TrustedContactId==contactId && x.OwnerUserId==id && x.IsActive);
        if(c is null) return NotFound(); c.IsActive=false;c.UpdatedAt=DateTime.UtcNow;await _db.SaveChangesAsync();return Ok();
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> PrivateMessages(int assignmentId)
    {
        if(!TryGetAuthenticatedUserId(out var id)||await PrivateMessagingOperations.AccessAsync(_db,assignmentId,id,false) is null) return Forbid();
        return Json(await _db.TherapistMessages.AsNoTracking().Where(m=>_db.TherapistConversations.Any(c=>c.ConversationId==m.ConversationId && c.AssignmentId==assignmentId))
            .OrderBy(m=>m.SentAt).ThenBy(m=>m.MessageId).Select(m=>new {m.MessageId,m.SenderUserId,m.MessageText,m.SentAt}).ToListAsync());
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> SendPrivateMessage(int assignmentId,string? message)
    {
        if(!TryGetAuthenticatedUserId(out var id)) return Challenge();
        return await PrivateMessagingOperations.SendAsync(_db,assignmentId,id,message) ? Ok() : Forbid();
    }
}
