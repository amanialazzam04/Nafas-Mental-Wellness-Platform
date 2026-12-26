using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize(Roles = "Personal User,Family Member")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PaymentsController : Controller
{
    private readonly NafasDbContext _db;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _environment;
    public PaymentsController(NafasDbContext db, IConfiguration config, IWebHostEnvironment environment)
        => (_db, _config, _environment) = (db, config, environment);
    private bool DemoEnabled => _environment.IsEnvironment("NafasDemo") &&
        _config["Payment:Mode"] == "Demo" && DemoPaymentOperations.IsDemoDatabase(_db);
    private int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRenewal(string type)
    {
        if (Actor == 0 || !await PersonalFinanceOperations.CancelRenewalAsync(_db, Actor, type)) return BadRequest();
        return User.IsInRole("Family Member") ? RedirectToAction("ProfileSettings", "Family") : RedirectToAction("Profile", "Personal");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Prepare(string target, long id)
    {
        if (Actor == 0 || !ModelState.IsValid) return BadRequest();
        var result = await PaymentPreparationOperations.PrepareAsync(_db, Actor, target, id);
        if (result is null) return BadRequest("Payment unavailable.");
        return RedirectToAction(nameof(Details), new { id = result.PaymentId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(long id)
    {
        if (Actor == 0 || !await PaymentPreparationOperations.CancelPreparedAsync(_db, Actor, id)) return BadRequest();
        return RedirectToAction(nameof(Details), new { id });
    }
    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        var payment = await PaymentPreparationOperations.ReadOwnAsync(_db, Actor, id);
        ViewBag.DemoEnabled = DemoEnabled;
        ViewBag.CanRequestRefund = DemoEnabled && payment?.Status == "Verified" && payment.ConsultationRequestId != null &&
            await _db.ConsultationRequests.AnyAsync(r => r.ConsultationRequestId == payment.ConsultationRequestId &&
                r.RequesterUserId == Actor && (r.PersonalUserId == null || r.PersonalUserId == Actor) && r.FamilyConnectionId == null &&
                _db.TherapistSessions.Any(s => s.ConsultationRequestId == r.ConsultationRequestId &&
                    s.SessionStatus == "Scheduled" && s.SessionStartAt > DateTimeOffset.UtcNow)) &&
            !await _db.Refunds.AnyAsync(r => r.PaymentId == id && r.Status != "Rejected") &&
            !await _db.TherapistSettlementItems.AnyAsync(r => r.PaymentId == id);
        return payment is null ? NotFound() : View(payment);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DemoResult(long id, string outcome)
    {
        if (!DemoEnabled || Actor == 0) return NotFound();
        if (!DemoPaymentOperations.IsVerifiedDatabase(_db, await _db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS Value").SingleAsync()))
            return NotFound();
        return await DemoPaymentOperations.ProcessAsync(_db, Actor, id, outcome)
            ? RedirectToAction(nameof(Details), new { id }) : BadRequest("Demo payment unavailable.");
    }
}
