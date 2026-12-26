using System.Security.Claims;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;

namespace Nafas.Controllers;

public partial class PersonalController
{
    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> WellnessData()
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        return Json(await PersonalWellnessOperations.SnapshotAsync(_db,id));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMood(string? mood,string? reflection)
    {
        if(!TryGetAuthenticatedUserId(out var id)) return Challenge();
        return await PersonalWellnessOperations.AddMoodAsync(_db,id,mood,reflection) ? Ok() : BadRequest();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveActivity(string? name,bool completed)
    {
        if(!TryGetAuthenticatedUserId(out var id)) return Challenge();
        return await PersonalWellnessOperations.SetActivityAsync(_db,id,name,completed) ? Ok() : BadRequest();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveJournal(int? entryId,DateOnly date,string? title,string? content)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        var journalGate = HttpContext.RequestServices.GetRequiredService<Nafas.Services.AiDevelopment.JournalAiDevelopmentGate>();
        if (journalGate.Enabled) await journalGate.VerifyAsync(_db, HttpContext.RequestAborted);
        var today=DateOnly.FromDateTime(PersonalWellnessOperations.JordanNow());
        if(!ModelState.IsValid || date==default || date>today || title?.Length>150 ||
            string.IsNullOrWhiteSpace(content) || content.Length>5000) return BadRequest();
        JournalEntry entry;
        if(entryId.HasValue)
        {
            var existing=await _db.JournalEntries.SingleOrDefaultAsync(e=>e.JournalEntryId==entryId && e.UserId==id);
            if(existing is null) return NotFound();
            entry=existing; entry.UpdatedAt=DateTime.UtcNow;
        }
        else
        {
            entry=new JournalEntry {UserId=id,CreatedAt=DateTime.UtcNow};
            _db.JournalEntries.Add(entry);
        }
        entry.EntryDate=date; entry.Title=string.IsNullOrWhiteSpace(title)?null:title.Trim(); entry.EntryText=content.Trim();
        await _db.SaveChangesAsync(); return Ok();
    }

    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> JournalData()
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        var entries=await _db.JournalEntries.AsNoTracking().Where(e=>e.UserId==id)
            .OrderByDescending(e=>e.EntryDate).ThenByDescending(e=>e.JournalEntryId)
            .Select(e=>new {e.JournalEntryId,e.EntryDate,e.Title,e.EntryText}).ToListAsync();
        return Json(entries);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteJournal(int entryId)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        var gate = HttpContext.RequestServices.GetRequiredService<Nafas.Services.AiDevelopment.JournalAiDevelopmentGate>();
        if (gate.Enabled)
        {
            await gate.VerifyAsync(_db, HttpContext.RequestAborted);
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var coordinator = HttpContext.RequestServices.GetRequiredService<Nafas.Services.AiDevelopment.AiDevelopmentCoordinator>();
            // Serialize with request finalization before checking or deleting the owned entry.
            await coordinator.PrepareDeletionAsync(id, null, entryId, false);
            var selected = await _db.JournalEntries.SingleOrDefaultAsync(e => e.JournalEntryId == entryId && e.UserId == id);
            if (selected is null) return NotFound();
            _db.JournalEntries.Remove(selected);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok();
        }
        var entry=await _db.JournalEntries.SingleOrDefaultAsync(e=>e.JournalEntryId==entryId && e.UserId==id);
        if(entry is null) return NotFound();
        _db.JournalEntries.Remove(entry); await _db.SaveChangesAsync(); return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePersonalProfile(string? displayName,string? phone,DateOnly? birthDate,string? pronouns,string? language)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        displayName=displayName?.Trim(); phone=phone?.Trim(); pronouns=pronouns?.Trim();
        if(!ModelState.IsValid || string.IsNullOrWhiteSpace(displayName) || displayName.Length>100 ||
            phone?.Length>30 || pronouns?.Length>40 || language is not ("ar" or "en") ||
            birthDate> DateOnly.FromDateTime(PersonalWellnessOperations.JordanNow())) return BadRequest();
        var user=await _db.Users.Include(u=>u.UserProfile).SingleAsync(u=>u.UserId==id);
        if(user.UserProfile is null) return BadRequest();
        user.DisplayName=displayName; user.UpdatedAt=DateTime.UtcNow;
        user.UserProfile.Phone=phone; user.UserProfile.BirthDate=birthDate; user.UserProfile.Pronouns=pronouns;
        user.UserProfile.PreferredLanguage=language; user.UserProfile.UpdatedAt=DateTime.UtcNow;
        await _db.SaveChangesAsync();
        // Identity is always read from the cookie ID. Refresh display claims after an authorized update.
        var claims=User.Claims.Where(c=>c.Type!=ClaimTypes.Name && c.Type!="DisplayName").ToList();
        claims.Add(new Claim(ClaimTypes.Name,displayName)); claims.Add(new Claim("DisplayName",displayName));
        var principal=new ClaimsPrincipal(new ClaimsIdentity(claims,Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme));
        await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignInAsync(HttpContext,
            Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,principal);
        return Ok();
    }
}
public partial class PersonalController
{
    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ChatHistory()
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        var sessions=await _db.ChatSessions.AsNoTracking().Where(s=>s.PersonalUserId==id)
            .OrderByDescending(s=>s.CreatedAt).ThenByDescending(s=>s.ChatSessionId)
            .Select(s=>new { s.ChatSessionId,s.CreatedAt,s.EndedAt,s.SupportMode,
                Messages=s.ChatMessages.OrderBy(m=>m.SentAt).ThenBy(m=>m.ChatMessageId)
                    .Select(m=>new {m.SenderType,m.MessageContent,m.SentAt}).ToList() }).ToListAsync();
        return Json(sessions);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateChat(string? mode)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        await PersonalFinanceOperations.ExpireTrialAsync(_db,id);
        if(!await PersonalFinanceOperations.AiEligibleAsync(_db,id)) return StatusCode(403);
        if(mode is not ("emotional" or "educational" or "routine")) return BadRequest();
        var chat=new ChatSession { PersonalUserId=id,CreatedAt=DateTime.UtcNow,SupportMode=mode };
        _db.ChatSessions.Add(chat); await _db.SaveChangesAsync(); return Json(new {chat.ChatSessionId});
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendChatMessage(int chatSessionId,string? message)
    {
        if (HttpContext.RequestServices.GetRequiredService<Nafas.Services.AiDevelopment.PersonalAiDevelopmentGate>().Enabled)
            return Conflict();
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        await PersonalFinanceOperations.ExpireTrialAsync(_db,id);
        if(!await PersonalFinanceOperations.AiEligibleAsync(_db,id)) return StatusCode(403);
        if(string.IsNullOrWhiteSpace(message) || message.Length>2000) return BadRequest();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var session=await _db.ChatSessions.FromSqlInterpolated($"SELECT * FROM dbo.ChatSessions WITH (UPDLOCK,HOLDLOCK) WHERE ChatSessionID={chatSessionId} AND PersonalUserID={id}").SingleOrDefaultAsync();
        if(session is null || session.EndedAt!=null) return NotFound();
        _db.ChatMessages.Add(new ChatMessage {ChatSessionId=chatSessionId,SenderType="User",MessageContent=message.Trim(),SentAt=DateTime.UtcNow});
        await _db.SaveChangesAsync(); await tx.CommitAsync(); return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EndChat(int chatSessionId)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var session=await _db.ChatSessions.FromSqlInterpolated($"SELECT * FROM dbo.ChatSessions WITH (UPDLOCK,HOLDLOCK) WHERE ChatSessionID={chatSessionId} AND PersonalUserID={id}").SingleOrDefaultAsync();
        if(session is null) return NotFound();
        session.EndedAt ??= DateTime.UtcNow; await _db.SaveChangesAsync(); await tx.CommitAsync(); return Ok();
    }
}
public partial class PersonalController
{
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<IActionResult> SaveProfilePhoto(IFormFile? photo)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        if(photo is null || photo.Length is < 12 or > 1900000) return BadRequest();
        using var memory=new MemoryStream();
        await photo.CopyToAsync(memory);
        var bytes=memory.ToArray();
        if(!PersonalWellnessOperations.IsValidPng(bytes)) return BadRequest();
        var user=await _db.UserProfiles.SingleOrDefaultAsync(p=>p.UserId==id);
        if(user is null) return NotFound();
        var root=Path.Combine(HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().ContentRootPath,"App_Data","ProfilePhotos");
        Directory.CreateDirectory(root);
        var name=Guid.NewGuid().ToString("N")+".png";
        await System.IO.File.WriteAllBytesAsync(Path.Combine(root,name),bytes);
        // Only server-generated filenames are stored; old files are retained for controlled cleanup.
        user.ProfilePhotoFileReference=name; user.UpdatedAt=DateTime.UtcNow;
        await _db.SaveChangesAsync(); return Ok();
    }

    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ProfilePhoto()
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        var name=await _db.UserProfiles.AsNoTracking().Where(p=>p.UserId==id).Select(p=>p.ProfilePhotoFileReference).SingleOrDefaultAsync();
        if(name is null || Path.GetFileName(name)!=name || !System.Text.RegularExpressions.Regex.IsMatch(name,@"\A[0-9a-f]{32}\.(png|jpg)\z")) return NotFound();
        var path=Path.Combine(HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().ContentRootPath,"App_Data","ProfilePhotos",name);
        if(!System.IO.File.Exists(path)) return NotFound();
        Response.Headers["X-Content-Type-Options"]="nosniff";
        return PhysicalFile(path,name.EndsWith(".png")?"image/png":"image/jpeg");
    }
}

public partial class PersonalController
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLanguage(string? language)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        if(language is not ("ar" or "en")) return BadRequest();
        var profile=await _db.UserProfiles.SingleOrDefaultAsync(p=>p.UserId==id);
        if(profile is null) return NotFound();
        profile.PreferredLanguage=language; profile.UpdatedAt=DateTime.UtcNow;
        await _db.SaveChangesAsync(); return Ok();
    }
}

public partial class PersonalController
{
    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> MoodSummary(DateOnly? from, DateOnly? through)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        var today=DateOnly.FromDateTime(PersonalWellnessOperations.JordanNow());
        var first=from ?? today.AddDays(-6); var last=through ?? today;
        if(!ModelState.IsValid || first>last || last>today || first.DayNumber<today.DayNumber-366 || last==DateOnly.MaxValue) return BadRequest();
        var zone=TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        var start=TimeZoneInfo.ConvertTimeToUtc(first.ToDateTime(TimeOnly.MinValue),zone);
        var end=TimeZoneInfo.ConvertTimeToUtc(last.AddDays(1).ToDateTime(TimeOnly.MinValue),zone);
        var counts=await _db.MoodEntries.AsNoTracking().Where(m=>m.UserId==id && m.RecordedAt>=start && m.RecordedAt<end)
            .GroupBy(m=>m.MoodValue).Select(g=>new MoodCount(g.Key,g.Count())).ToListAsync();
        return Json(counts);
    }
}

public partial class PersonalController
{
    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> MoodHistory(int page=1)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        if(page is < 1 or > 100000) return BadRequest();
        var rows=await _db.MoodEntries.AsNoTracking().Where(m=>m.UserId==id)
            .OrderByDescending(m=>m.RecordedAt).ThenByDescending(m=>m.MoodEntryId)
            .Skip((page-1)*50).Take(50).Select(m=>new {m.MoodValue,m.Reflection,m.RecordedAt}).ToListAsync();
        return Json(rows);
    }

    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> ActivityHistory(int page=1)
    {
        if(!TryGetAuthenticatedUserId(out var id) || !await PersonalWellnessOperations.ActiveAsync(_db,id)) return Forbid();
        if(page is < 1 or > 100000) return BadRequest();
        var rows=await _db.ActivityEntries.AsNoTracking().Where(a=>a.UserId==id)
            .OrderByDescending(a=>a.ActivityDate).ThenByDescending(a=>a.ActivityEntryId)
            .Skip((page-1)*50).Take(50).Select(a=>new {a.ActivityName,a.ActivityDate,a.IsCompleted,a.CompletedAt}).ToListAsync();
        return Json(rows);
    }
}
