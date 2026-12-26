using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize(Roles = "Personal User,Family Member,Therapist")]
public class AppointmentsController : Controller
{
    private readonly NafasDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    public AppointmentsController(NafasDbContext db, IWebHostEnvironment env, IConfiguration config)
        => (_db, _env, _config) = (db, env, config);
    private int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(int requestId)
    {
        var page = await AppointmentOperations.PageAsync(_db, Actor, requestId);
        if (page is not null)
        {
            page.CanConfirm = page.CanConfirm && _env.IsEnvironment("NafasDemo") &&
                _config["Payment:Mode"] == "Demo" && DemoPaymentOperations.IsDemoDatabase(_db);
            ViewData["AppointmentFeedback"] = TempData["AppointmentFeedback"];
        }
        return page is null ? NotFound() : View(page);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Therapist")]
    public async Task<IActionResult> Propose(int requestId, DateTime? localStart)
    {
        if (!await AppointmentOperations.ProposeAsync(_db, Actor, requestId, localStart)) return BadRequest();
        return RedirectToAction(nameof(Index), new { requestId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Personal User,Family Member")]
    public async Task<IActionResult> Decide(int requestId, long proposalId, string decision)
    {
        if (!await AppointmentOperations.DecideAsync(_db, Actor, requestId, proposalId, decision)) return BadRequest();
        return RedirectToAction(nameof(Index), new { requestId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int requestId, long proposalId)
    {
        bool demo = _env.IsEnvironment("NafasDemo") && _config["Payment:Mode"] == "Demo" &&
            DemoPaymentOperations.IsDemoDatabase(_db) &&
            DemoPaymentOperations.IsVerifiedDatabase(_db, await _db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS Value").SingleAsync());
        try
        {
            if (!await AppointmentOperations.ConfirmAsync(_db, Actor, requestId, proposalId, demo))
                TempData["AppointmentFeedback"] = "Appointment could not be confirmed. Check approval, availability and verified payment. / تعذر تأكيد الموعد. تحقق من الموافقة والتوفر والدفع الموثق.";
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 59308 })
        {
            TempData["AppointmentFeedback"] = "Appointment confirmation is temporarily unavailable. Contact support. / تأكيد الموعد غير متاح مؤقتًا. يرجى التواصل مع الدعم.";
        }
        return RedirectToAction(nameof(Index), new { requestId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Personal User,Therapist")]
    public async Task<IActionResult> ActivateCare(int requestId)
    {
        if (!await AppointmentOperations.ActivateCareAsync(_db, Actor, requestId)) return BadRequest();
        return RedirectToAction(nameof(Index), new { requestId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Therapist")]
    public async Task<IActionResult> Complete(int requestId)
    {
        if (!await AppointmentOperations.CompleteAsync(_db, Actor, requestId)) return BadRequest();
        return RedirectToAction(nameof(Index), new { requestId });
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Therapist")]
    public async Task<IActionResult> ProposeReplacement(int requestId, DateTime? localStart)
    {
        if (!await ClosureOperations.ProposeReplacement(_db, Actor, requestId, localStart)) return BadRequest();
        return RedirectToAction(nameof(Index), new { requestId });
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Personal User,Family Member")]
    public async Task<IActionResult> DecideReplacement(int requestId, long proposalId, string decision)
    {
        if (!await ClosureOperations.DecideReplacement(_db, Actor, requestId, proposalId, decision)) return BadRequest();
        return RedirectToAction(nameof(Index), new { requestId });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyReplacement(int requestId, long proposalId)
    {
        bool demo = _env.IsEnvironment("NafasDemo") && _config["Payment:Mode"] == "Demo" &&
            DemoPaymentOperations.IsDemoDatabase(_db) &&
            DemoPaymentOperations.IsVerifiedDatabase(_db, await _db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS Value").SingleAsync());
        if (!await ClosureOperations.ApplyReplacement(_db, Actor, requestId, proposalId, demo)) return BadRequest();
        await HttpContext.RequestServices.GetRequiredService<MediaRoomOperations>().Recover(false);
        return RedirectToAction(nameof(Index), new { requestId });
    }}

