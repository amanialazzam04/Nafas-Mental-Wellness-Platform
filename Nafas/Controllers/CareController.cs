using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize(Roles = "Personal User,Therapist")]
public class CareController : Controller
{
    private readonly NafasDbContext _db;
    public CareController(NafasDbContext db) => _db = db;
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> End(int assignmentId, string reason)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Challenge();
        var role = User.IsInRole("Personal User") ? "Personal User" : "Therapist";
        if (!await TherapistCompletionOperations.EndCareAsync(_db, actor, role, assignmentId, reason)) return BadRequest();
        return RedirectToAction(role == "Therapist" ? "Sessions" : "Session", role == "Therapist" ? "Therapist" : "Personal");
    }
}
