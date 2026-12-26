using System.Net;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nafas.Data;

namespace Nafas.Controllers;

[AllowAnonymous]
[Route("MediaWebhook")]
public sealed class MediaWebhookController : Controller
{
    private readonly MediaRoomOperations media;
    private readonly IConfiguration config;
    public MediaWebhookController(MediaRoomOperations media,IConfiguration config)
    { this.media=media;this.config=config; }

    [HttpPost("LiveKit")]
    [RequestSizeLimit(65536)]
    public async Task<IActionResult> LiveKit()
    {
        if(!media.WebhooksEnabled || HttpContext.Connection.RemoteIpAddress is not IPAddress ip || !IPAddress.IsLoopback(ip))
            return NotFound();
        if(string.IsNullOrWhiteSpace(Request.Headers.Authorization))
            return Unauthorized();
        if(Request.ContentLength is >65536) return StatusCode(413);
        using var buffer=new MemoryStream();
        var chunk=new byte[8192];
        while(true)
        {
            int n; try { n=await Request.Body.ReadAsync(chunk); } catch(Microsoft.AspNetCore.Http.BadHttpRequestException) { return StatusCode(413); }
            if(n==0) break;
            if(buffer.Length+n>65536) return StatusCode(413);
            await buffer.WriteAsync(chunk.AsMemory(0,n));
        }
        WebhookEvent ev;
        try
        {
            var receiver=new WebhookReceiver(config["LiveKit:ApiKey"],config["LiveKit:ApiSecret"]);
            ev=receiver.Receive(buffer.ToArray(),Request.Headers.Authorization.ToString(),false,true);
        }
        catch(Exception) { return Unauthorized(); }
        try { return await media.ApplyWebhook(ev) ? Ok() : BadRequest(); }
        catch(Exception) { return StatusCode(503); }
    }
}
