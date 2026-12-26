using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Services.AiDevelopment;
using Nafas.Services.LocalAi;

namespace Nafas.Controllers;

public partial class PersonalController
{
    private async Task<bool> VerifyJournalAiAsync(CancellationToken ct)
    {
        var gate = HttpContext.RequestServices.GetRequiredService<JournalAiDevelopmentGate>();
        if (!gate.Enabled || !TryGetAuthenticatedUserId(out var id)) return false;
        await gate.VerifyAsync(_db, ct);
        return await PersonalWellnessOperations.ActiveAsync(_db, id);
    }

    private AiDevelopmentCoordinator JournalCoordinator =>
        HttpContext.RequestServices.GetRequiredService<AiDevelopmentCoordinator>();

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> JournalAiConsentStatus(CancellationToken ct)
    {
        if (!await VerifyJournalAiAsync(ct) || !TryGetAuthenticatedUserId(out var id)) return NotFound();
        var latest = await _db.AiProcessingConsentEvents.AsNoTracking()
            .Where(x => x.UserId == id && x.FeatureCode == "JournalReflection")
            .OrderByDescending(x => x.EventId).Select(x => new { x.Decision, x.ScopeVersion }).FirstOrDefaultAsync(ct);
        return Json(new { granted = latest?.Decision == 1 && latest.ScopeVersion == AiConsentDrafts.JournalVersion,
            eligible = await PersonalFinanceOperations.AiEligibleAsync(_db, id),
            version = AiConsentDrafts.JournalVersion,
            textAr = AiConsentDrafts.Text(AiFeature.JournalReflection, "ar"),
            textEn = AiConsentDrafts.Text(AiFeature.JournalReflection, "en") });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> JournalAiConsent(bool agree, string? version, CancellationToken ct)
    {
        if (!await VerifyJournalAiAsync(ct)) return NotFound();
        if (!agree || version != AiConsentDrafts.JournalVersion || !TryGetAuthenticatedUserId(out var id) ||
            !await PersonalFinanceOperations.AiEligibleAsync(_db, id)) return BadRequest();
        return await JournalCoordinator.GrantAsync(User, AiFeature.JournalReflection, true, ct) ? Ok() : Forbid();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> WithdrawJournalAiConsent(CancellationToken ct)
    {
        if (!await VerifyJournalAiAsync(ct)) return NotFound();
        return await JournalCoordinator.WithdrawAsync(User, AiFeature.JournalReflection, ct) ? Ok() : Forbid();
    }

    // Independent guidance remains available without subscription, consent or provider.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> JournalAiSafety(int journalEntryId, string? language, CancellationToken ct)
    {
        if (!await VerifyJournalAiAsync(ct) || !TryGetAuthenticatedUserId(out var id)) return NotFound();
        if (language is not ("ar" or "en")) return BadRequest();
        var content = await _db.JournalEntries.AsNoTracking()
            .Where(x => x.JournalEntryId == journalEntryId && x.UserId == id)
            .Select(x => x.EntryText).SingleOrDefaultAsync(ct);
        if (content is null) return NotFound();
        var risk = AiSafety.Route(content);
        return Json(new { guidance = risk == AiRisk.General ? null : AiSafety.Fallback(risk, language) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateJournalReflection(int journalEntryId, Guid clientRequestId,
        string? language, CancellationToken ct)
    {
        if (!await VerifyJournalAiAsync(ct)) return NotFound();
        if (language is not ("ar" or "en")) return BadRequest();
        var client = HttpContext.RequestServices.GetRequiredService<OllamaFoundationClient>();
        var result = await JournalCoordinator.RunAsync(User,
            new(clientRequestId, AiFeature.JournalReflection, language, JournalEntryId: journalEntryId),
            client.GenerateJournalAsync, ct);
        return Json(new { code = result.Code, generated = result.Code == "Complete",
            text = result.Code is "Complete" or "SafetyBlocked" ? result.Text : null });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelJournalReflection(Guid clientRequestId, CancellationToken ct)
    {
        if (!await VerifyJournalAiAsync(ct)) return NotFound();
        return await JournalCoordinator.CancelJournalAsync(User, clientRequestId, ct) ? Ok() : Conflict();
    }
}
