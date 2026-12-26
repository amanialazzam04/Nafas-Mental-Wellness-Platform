using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize(Roles = "Personal User,Therapist")]
public class PrivateReceiptsController : Controller
{
    private readonly NafasDbContext _db;
    public PrivateReceiptsController(NafasDbContext db) => _db = db;
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Read(int assignmentId, long messageId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor)) return Challenge();
        return await PrivateMessagingOperations.MarkReadAsync(_db, assignmentId, actor, messageId) ? Ok() : Forbid();
    }
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> List(int assignmentId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int actor) ||
            await PrivateMessagingOperations.AccessAsync(_db, assignmentId, actor, false) is null) return Forbid();
        return Json(await PrivateMessagingOperations.ReadReceiptsAsync(_db, assignmentId, actor));
    }
}
