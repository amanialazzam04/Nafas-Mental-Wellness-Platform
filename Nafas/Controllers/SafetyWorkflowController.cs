using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Services.AiDevelopment;
using Nafas.Services.SafetyWorkflow;

namespace Nafas.Controllers;

[Authorize, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SafetyWorkflowController(NafasDbContext db, SafetyWorkflowGate gate,
    SafetyEventTokens tokens, ILogger<SafetyWorkflowController> log) : Controller
{
    private int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private bool Arabic(string language) => language == "ar";
    private async Task<bool> Ready(CancellationToken ct)
    {
        if (!gate.Enabled || Actor <= 0) return false;
        await gate.VerifyAsync(db, ct);
        return true;
    }

    [HttpPost, Authorize(Roles = "Personal User"), ValidateAntiForgeryToken, EnableRateLimiting("safety")]
    public async Task<IActionResult> CheckPersonal(string? message, string language, string? eventToken,
        bool acknowledged, CancellationToken ct)
    {
        if (!gate.Enabled || Actor <= 0 || language is not ("ar" or "en") ||
            string.IsNullOrWhiteSpace(message) || message.Length > 2000) return BadRequest();
        return await Evaluate(message, "PersonalSupport", language, eventToken, acknowledged, ct);
    }

    [HttpPost, Authorize(Roles = "Personal User"), ValidateAntiForgeryToken, EnableRateLimiting("safety")]
    public async Task<IActionResult> CheckJournal(int journalEntryId, string language, string? eventToken,
        bool acknowledged, CancellationToken ct)
    {
        if (!await Ready(ct) || language is not ("ar" or "en")) return NotFound();
        var text = await db.JournalEntries.AsNoTracking().Where(j => j.JournalEntryId == journalEntryId && j.UserId == Actor)
            .Select(j => j.EntryText).SingleOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(text) || text.Length > 7000) return NotFound();
        return await Evaluate(text, "JournalReflection", language, eventToken, acknowledged, ct);
    }

    [HttpPost, Authorize(Roles = "Family Member"), ValidateAntiForgeryToken, EnableRateLimiting("safety")]
    public IActionResult CheckFamily(string? message, string language)
    {
        if (!gate.Enabled || Actor <= 0 || language is not ("ar" or "en") ||
            string.IsNullOrWhiteSpace(message) || message.Length > 2000) return BadRequest();
        var risk = AiSafety.Route(message);
        return Json(new { guidance = risk == AiRisk.General ? null : AiSafety.Fallback(risk, language), persisted = false });
    }

    private async Task<IActionResult> Evaluate(string text, string source, string language, string? token,
        bool acknowledged, CancellationToken ct)
    {
        var risk = AiSafety.Route(text);
        var guidance = risk == AiRisk.General ? null : AiSafety.Fallback(risk, language);
        if (risk != AiRisk.Crisis || !acknowledged || !SafetySignalPolicy.EligiblePersonalSignal(text))
            return Json(new { guidance, persisted = false, eventToken = (string?)null });
        if (string.IsNullOrEmpty(token))
            return Json(new { guidance, persisted = false, eventToken = tokens.Issue(Actor, source, text) });
        var eventId = tokens.Validate(token, Actor, source, text);
        if (eventId is null) return BadRequest(new { guidance, code = "InvalidEvent" });
        try
        {
            if (!await Ready(ct)) return NotFound();
            var alert = await SafetyWorkflowOperations.CreateSafetyAlertAsync(db, Actor, eventId.Value, source, text, true, ct);
            return Json(new { guidance, persisted = alert.HasValue, eventToken = (string?)null });
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException or TimeoutException)
        {
            log.LogWarning("Safety alert persistence failed ({FailureType}).", ex.GetType().Name);
            return Json(new { guidance, persisted = false, code = "PersistenceUnavailable" });
        }
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewFamily(int alertId, int connectionId, int recipientId,
        string? reason, bool harmReviewed, CancellationToken ct)
    {
        if (!await Ready(ct) || !await ClinicalSafetyGroupOperations.PermissionAsync(db, Actor, "admin.access")) return Forbid();
        var ok = await SafetyWorkflowOperations.ReviewFamilyDisclosureAsync(db, Actor, alertId, connectionId, recipientId, reason, harmReviewed, ct);
        return ok ? RedirectToAction("SafetyAlerts", "Admin") : Conflict();
    }

    [HttpGet, Authorize(Roles = "Family Member")]
    public async Task<IActionResult> FamilyNotice(long notificationId, CancellationToken ct)
    {
        if (!await Ready(ct)) return NotFound();
        if (!await SafetyWorkflowOperations.VisibleFamilyNotices(db, Actor).AnyAsync(n => n.NotificationId == notificationId, ct))
            return NotFound();
        return View("FamilyNotice");
    }
}
