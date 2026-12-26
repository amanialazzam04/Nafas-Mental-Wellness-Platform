using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Nafas.Data;

namespace Nafas.Controllers;

[Authorize(Roles="Personal User,Family Member,Therapist")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class MediaController : Controller
{
    private readonly MediaRoomOperations operations;
    public MediaController(MediaRoomOperations operations) => this.operations=operations;
    private int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> Waiting(int? sessionId,int? groupId)
    {
        if (!ModelState.IsValid) return BadRequest();
        var page=await operations.Page(Actor,sessionId,groupId);
        return page is null ? NotFound("The waiting room is unavailable or expired. / غرفة الانتظار غير متاحة أو انتهى وقتها.") : View(page);
    }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Therapist")]
    public async Task<IActionResult> Start(int? sessionId,int? groupId)
    {
        if(!ModelState.IsValid || !await operations.Start(Actor,sessionId,groupId)) return BadRequest();
        return RedirectToAction(nameof(Waiting),new {sessionId,groupId});
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(int? sessionId,int? groupId)
    {
        if(!ModelState.IsValid) return BadRequest();
        var token=await operations.Token(Actor,sessionId,groupId);
        return token is null ? Forbid() : Json(token);
    }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Therapist")]
    public async Task<IActionResult> End(int? sessionId,int? groupId)
    {
        if(!ModelState.IsValid || !await operations.End(Actor,sessionId,groupId)) return BadRequest();
        return RedirectToAction(nameof(Waiting),new {sessionId,groupId});
    }
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Therapist")]
    public async Task<IActionResult> Remove(int? sessionId,int? groupId,long participantId)
    {
        if(!ModelState.IsValid || !await operations.Remove(Actor,sessionId,groupId,participantId)) return BadRequest();
        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> Group(int groupId)
    {
        var page=await operations.Page(Actor,null,groupId);
        return page is { State: "Live" } ? View(page) : NotFound();
    }
    [HttpGet]
    public async Task<IActionResult> Individual(int sessionId)
    {
        var page=await operations.Page(Actor,sessionId,null);
        return page is { State: "Live", CanJoin: true } ? View(page) : NotFound();
    }

    [HttpGet]
    public async Task<IActionResult> IndividualState(int sessionId)
    {
        var page=await operations.Page(Actor,sessionId,null);
        if(page is not { State: "Live", CanJoin: true }) return Forbid();
        return Json(new { serverNow=DateTimeOffset.UtcNow, endsAt=page.End });
    }
    [HttpGet]
    public async Task<IActionResult> GroupState(int groupId)
    {
        var state=await operations.GroupState(Actor,groupId);
        if(state is null && await operations.WasRemovedFromGroup(Actor,groupId))
            return StatusCode(StatusCodes.Status403Forbidden,new { reason="removed" });
        return state is null ? Forbid() : Json(state);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Hand(int groupId,bool raised) =>
        await operations.Hand(Actor,groupId,raised) ? Ok() : BadRequest();

    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Therapist")]
    public async Task<IActionResult> Mute(int groupId,string key) =>
        await operations.Mute(Actor,groupId,key??"") ? Ok() : BadRequest();

    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Therapist")]
    public async Task<IActionResult> RemoveGroup(int groupId,string key) =>
        await operations.RemoveGroup(Actor,groupId,key??"") ? Ok() : BadRequest();
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Therapist")]
    public async Task<IActionResult> EndGroup(int groupId) =>
        await operations.End(Actor,null,groupId) ? Ok() : BadRequest();
}
