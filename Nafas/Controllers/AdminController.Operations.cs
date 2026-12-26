using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Models;

namespace Nafas.Controllers;

public partial class AdminController
{
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ReportsAnalytics(DateOnly? from, DateOnly? to)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        if (!ModelState.IsValid) return BadRequest();
        ViewData["Analytics"] = true;
        return View(await AdminOperations.MetricsAsync(_db, id, from, to));
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> FamilyConnections(string? status)
    {
        if (status is not (null or "" or "Pending" or "Accepted" or "Rejected" or "Cancelled" or "Revoked"))
            return BadRequest();
        return View(await AdminOperations.ConnectionsAsync(_db, string.IsNullOrEmpty(status) ? null : status));
    }


    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ProfileSettings()
    {
        if (!TryGetActorId(out var id)) return Challenge();
        var page = await (from u in _db.Users.AsNoTracking()
            join p in _db.UserProfiles.AsNoTracking() on u.UserId equals p.UserId
            where u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == "Admin"
            select new AdminProfilePage { DisplayName = u.DisplayName, Email = u.Email, Language = p.PreferredLanguage })
            .SingleOrDefaultAsync();
        return page is null ? Forbid() : View(page);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAdminProfile(AdminProfileInput input)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        if (!ModelState.IsValid || input.Language is not ("ar" or "en") || input.DisplayName.Trim().Length < 2)
        { TempData["AdminError"] = "Invalid profile settings."; return RedirectToAction(nameof(ProfileSettings)); }
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await _db.Users.SingleOrDefaultAsync(u => u.UserId == id && u.AccountStatus == "Active" && u.Role.RoleName == "Admin");
        var profile = await _db.UserProfiles.SingleOrDefaultAsync(p => p.UserId == id);
        if (user is null || profile is null || !await AdminOperations.CanAsync(_db, id, "admin.access")) return Forbid();
        user.DisplayName = input.DisplayName.Trim(); user.UpdatedAt = DateTime.UtcNow;
        profile.PreferredLanguage = input.Language; profile.UpdatedAt = DateTime.UtcNow;
        _db.AuditLogs.Add(NewAudit(id, "admin.profile.updated", "User", id.ToString(), null));
        await _db.SaveChangesAsync(); await tx.CommitAsync();
        var authentication=await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (authentication.Succeeded && authentication.Principal?.Identity is ClaimsIdentity current)
        {
            var identity=new ClaimsIdentity(current);
            foreach(var claim in identity.FindAll(ClaimTypes.Name).Concat(identity.FindAll("DisplayName")).ToList())
                identity.RemoveClaim(claim);
            identity.AddClaim(new Claim(ClaimTypes.Name,user.DisplayName));
            identity.AddClaim(new Claim("DisplayName",user.DisplayName));
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),authentication.Properties);
        }
        TempData["AdminNotice"] = "Profile updated.";
        return RedirectToAction(nameof(ProfileSettings));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAdminLanguage(string language, string? returnAction)
    {
        if (!TryGetActorId(out var id) || language is not ("ar" or "en")) return BadRequest();
        var profile=await _db.UserProfiles.SingleOrDefaultAsync(p=>p.UserId==id);
        if (profile is null || !await AdminOperations.CanAsync(_db,id,"admin.access")) return Forbid();
        profile.PreferredLanguage=language; profile.UpdatedAt=DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AdminNotifications()
    {
        if (!TryGetActorId(out var id)) return Challenge();
        var page=await NotificationOperations.BuildListAsync(_db, id, "Admin");
        
        return Json(new {page.UnreadCount, items=page.Items.Select(n=>new {n.NotificationId,n.DisplayText,n.IsRead,n.TargetPath})});
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadAdminNotification(long notificationId)
    {
        if (!TryGetActorId(out var id)) return Challenge();
        await NotificationOperations.MarkReadAsync(_db, id, notificationId);
        return Ok();
    }

    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Notifications()
    {
        if(!TryGetActorId(out var id))return Challenge();
        return View(await NotificationOperations.BuildListAsync(_db,id,"Admin"));
    }
}


