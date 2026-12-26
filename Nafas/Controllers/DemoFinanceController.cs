using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize]
public class DemoFinanceController : Controller
{
    private readonly NafasDbContext _db;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    public DemoFinanceController(NafasDbContext db, IConfiguration config, IWebHostEnvironment env)
        => (_db, _config, _env) = (db, config, env);
    private int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private async Task<bool> EnabledAsync() => _env.IsEnvironment("NafasDemo") && _config["Payment:Mode"] == "Demo" &&
        DemoPaymentOperations.IsDemoDatabase(_db) &&
        DemoPaymentOperations.IsVerifiedDatabase(_db, await _db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS Value").SingleAsync());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Personal User,Family Member")]
    public async Task<IActionResult> RequestRefund(long paymentId, string reason)
    {
        if (!await EnabledAsync()) return NotFound();
        return await DemoFinanceOperations.RequestRefundAsync(_db, Actor, paymentId, reason)
            ? RedirectToAction("Details", "Payments", new { id = paymentId }) : BadRequest();
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Therapist")]
    public async Task<IActionResult> TherapistCancel(long paymentId, string reason)
    {
        if (!await EnabledAsync()) return NotFound();
        if (!await DemoFinanceOperations.TherapistCancelAsync(_db, Actor, paymentId, reason)) return BadRequest();
        await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().Recover(false);
        return RedirectToAction("Sessions", "Therapist");
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> RecordLateRefund(long paymentId, decimal percentage, string reason, bool entitlementConfirmed)
    {
        if (!await EnabledAsync()) return NotFound();
        if (!await PersonalFinanceOperations.CanFinanceAsync(_db, Actor, "finance.manage")) return Forbid();
        if (!entitlementConfirmed || !ModelState.IsValid) return BadRequest();
        return await DemoFinanceOperations.RecordLateRefundAsync(_db, Actor, paymentId, percentage, reason)
            ? RedirectToAction("FinanceRevenue", "Admin") : BadRequest();
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReviewRefund(long refundId, bool approve)
    {
        if (!await EnabledAsync()) return NotFound();
        if (!await PersonalFinanceOperations.CanFinanceAsync(_db, Actor, "finance.manage")) return Forbid();
        bool reviewed = await DemoFinanceOperations.ReviewRefundAsync(_db, Actor, refundId, approve);
        TempData["FinanceNotice"] = reviewed ? "Refund review recorded."
            : "Review was not recorded. Mandatory cancellation entitlements cannot be rejected. Check the payment and policy.";
        return RedirectToAction("FinanceRevenue", "Admin");
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateSettlement(int therapistId, DateOnly month)
    {
        if (!await EnabledAsync()) return NotFound();
        if (!await PersonalFinanceOperations.CanFinanceAsync(_db, Actor, "finance.manage")) return Forbid();
        return await DemoFinanceOperations.CreateSettlementAsync(_db, Actor, therapistId, month)
            ? RedirectToAction("FinanceRevenue", "Admin") : BadRequest();
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReviewSettlement(long settlementId, bool complete)
    {
        if (!await EnabledAsync()) return NotFound();
        if (!await PersonalFinanceOperations.CanFinanceAsync(_db, Actor, "finance.manage")) return Forbid();
        return await DemoFinanceOperations.ReviewSettlementAsync(_db, Actor, settlementId, complete)
            ? RedirectToAction("FinanceRevenue", "Admin") : BadRequest();
    }
}
