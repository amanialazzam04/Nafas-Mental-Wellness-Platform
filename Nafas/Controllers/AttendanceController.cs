using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize(Roles="Personal User,Family Member,Therapist")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class AttendanceController : Controller
{
    private readonly MediaRoomOperations media;
    public AttendanceController(MediaRoomOperations media) => this.media=media;
    [HttpGet]
    public async Task<IActionResult> Index(int? sessionId,int? groupId)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int actor) || !ModelState.IsValid)
            return Forbid();
        var page=await media.Attendance(actor,sessionId,groupId);
        return page is null ? NotFound() : View(page);
    }
}
