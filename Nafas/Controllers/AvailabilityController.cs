using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize(Roles = "Therapist")]
public class AvailabilityController : Controller
{
    private readonly NafasDbContext _db;
    public AvailabilityController(NafasDbContext db) => _db = db;
    private int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index() => View(await AppointmentOperations.WindowsAsync(_db, Actor));
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(DateTime? startLocal, DateTime? endLocal) =>
        await AppointmentOperations.AddWindowAsync(_db, Actor, startLocal, endLocal)
            ? RedirectToAction(nameof(Index)) : BadRequest();
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int windowId) =>
        await AppointmentOperations.RemoveWindowAsync(_db, Actor, windowId)
            ? RedirectToAction(nameof(Index)) : BadRequest();
}
