using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;
using Nafas.Services.AiDevelopment;
using Nafas.Services.LocalAi;

namespace Nafas.Controllers;

public partial class PersonalController
{
    private async Task<bool> VerifyPersonalAiAsync(CancellationToken ct)
    {
        var gate = HttpContext.RequestServices.GetRequiredService<PersonalAiDevelopmentGate>();
        if (!gate.Enabled || !TryGetAuthenticatedUserId(out var id)) return false;
        await gate.VerifyAsync(_db, ct);
        return await PersonalWellnessOperations.ActiveAsync(_db, id);
    }

    private AiDevelopmentCoordinator PersonalCoordinator =>
        HttpContext.RequestServices.GetRequiredService<AiDevelopmentCoordinator>();

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PersonalAiConsentStatus(CancellationToken ct)
    {
        if (!await VerifyPersonalAiAsync(ct) || !TryGetAuthenticatedUserId(out var id)) return NotFound();
        var latest = await _db.AiProcessingConsentEvents.AsNoTracking()
            .Where(x => x.UserId == id && x.FeatureCode == "PersonalSupport")
            .OrderByDescending(x => x.EventId).Select(x => new { x.Decision, x.ScopeVersion }).FirstOrDefaultAsync(ct);
        return Json(new { granted = latest?.Decision == 1 && latest.ScopeVersion == AiConsentDrafts.PersonalVersion,
            version = AiConsentDrafts.PersonalVersion,
            textAr = AiConsentDrafts.Text(AiFeature.PersonalSupport, "ar"),
            textEn = AiConsentDrafts.Text(AiFeature.PersonalSupport, "en") });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PersonalAiConsent(bool agree, string? version, CancellationToken ct)
    {
        if (!await VerifyPersonalAiAsync(ct)) return NotFound();
        if (!agree || version != AiConsentDrafts.PersonalVersion || !TryGetAuthenticatedUserId(out var id) ||
            !await PersonalFinanceOperations.AiEligibleAsync(_db, id)) return BadRequest();
        return await PersonalCoordinator.GrantAsync(User, AiFeature.PersonalSupport, true, ct) ? Ok() : Forbid();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> WithdrawPersonalAiConsent(CancellationToken ct)
    {
        if (!await VerifyPersonalAiAsync(ct)) return NotFound();
        return await PersonalCoordinator.WithdrawAsync(User, AiFeature.PersonalSupport, ct) ? Ok() : Forbid();
    }

    // Independent of subscription, AI consent and provider availability. Nothing is persisted.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PersonalAiSafety(string? message, string? language, CancellationToken ct)
    {
        if (!await VerifyPersonalAiAsync(ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(message) || message.Length > 2000 || language is not ("ar" or "en"))
            return BadRequest();
        var risk = AiSafety.Route(message);
        return Json(new { guidance = risk == AiRisk.General ? null : AiSafety.Fallback(risk, language) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GeneratePersonalAi(int chatSessionId, Guid clientRequestId,
        string? message, string? language, CancellationToken ct)
    {
        if (!await VerifyPersonalAiAsync(ct)) return NotFound();
        if (language is not ("ar" or "en")) return BadRequest();
        var client = HttpContext.RequestServices.GetRequiredService<OllamaFoundationClient>();
        var result = await PersonalCoordinator.RunAsync(User,
            new(clientRequestId, AiFeature.PersonalSupport, language, message, chatSessionId),
            client.GeneratePersonalAsync, ct);
        return Json(new { code = result.Code, text = result.Text,
            generated = result.Code == "Complete" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelPersonalAi(Guid clientRequestId, CancellationToken ct)
    {
        if (!await VerifyPersonalAiAsync(ct)) return NotFound();
        return await PersonalCoordinator.CancelPersonalAsync(User, clientRequestId, ct) ? Ok() : Conflict();
    }
}
