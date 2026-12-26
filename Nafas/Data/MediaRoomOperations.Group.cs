using System.Data;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public sealed partial class MediaRoomOperations
{
    // Only the signed-in user's own removal is disclosed.
    public Task<bool> WasRemovedFromGroup(int actor,int groupId) =>
        db.AuditLogs.AsNoTracking().AnyAsync(a=>a.ActionCode=="media.access.removed" &&
            a.EntityType=="MediaGroup" && a.EntityId==groupId.ToString() && a.Reason==actor.ToString());

    private async Task<(MediaRoom Room, bool Host, DateTime Now)?> GroupAccess(int actor, int groupId)
    {
        if (!Enabled || !gate.Ready) return null;
        var now=await Now();
        var access=await Eligible(actor,null,groupId,now);
        var room=await Current(null,groupId);
        if (access is null || room?.State!="Live" || now<room.StartsAt.UtcDateTime ||
            now>=room.EndsAt.UtcDateTime) return null;
        return (room,access.Value.IsTherapist,now);
    }

    public async Task<object?> GroupState(int actor,int groupId)
    {
        await gate.Mutex.WaitAsync();
        try
        {
            var access=await GroupAccess(actor,groupId);
            if(access is null) return null;
            var (room,host,now)=access.Value;
            var me=await db.MediaParticipants.SingleOrDefaultAsync(p=>p.MediaRoomId==room.MediaRoomId && p.UserId==actor);
            if(me is null) return null;
            var connected=await Provider.ListParticipants(new ListParticipantsRequest {Room=room.RoomKey});
            var people=await db.MediaParticipants.AsNoTracking().Where(p=>p.MediaRoomId==room.MediaRoomId).ToListAsync();
            var owner=await db.GroupSessions.Where(g=>g.GroupSessionId==groupId).Select(g=>g.TherapistUserId).SingleAsync();
            // Hand decisions follow the user across technical room rotations.
            var hands=await (from e in db.MediaModerationEvents.AsNoTracking()
                             join p in db.MediaParticipants on e.TargetParticipantId equals p.MediaParticipantId
                             join r in db.MediaRooms on e.MediaRoomId equals r.MediaRoomId
                             where r.GroupSessionId==groupId && e.Outcome=="Succeeded" &&
                                (e.Action=="RaiseHand" || e.Action=="LowerHand")
                             orderby e.MediaModerationEventId descending
                             select new {p.UserId,e.Action}).ToListAsync();
            var handMap=hands.GroupBy(x=>x.UserId).ToDictionary(x=>x.Key,x=>x.First().Action=="RaiseHand");
            var members=connected.Participants.Where(p=>people.Any(x=>x.ParticipantKey==p.Identity))
                .Select(p=>{
                    var row=people.Single(x=>x.ParticipantKey==p.Identity);
                    return new { key=row.ParticipantKey,alias=row.DisplayAlias,host=row.UserId==owner,
                        self=row.UserId==actor,hand=handMap.GetValueOrDefault(row.UserId),
                        microphone=p.Tracks.Any(t=>t.Source==TrackSource.Microphone && !t.Muted) };
                }).ToList();
            return new {host,ownKey=me.ParticipantKey,serverNow=new DateTimeOffset(now,TimeSpan.Zero),
                startsAt=room.StartsAt,endsAt=room.EndsAt,members};
        }
        catch(Exception ex) { log.LogWarning("Group state unavailable: {Type}",ex.GetType().Name); return null; }
        finally { gate.Mutex.Release(); }
    }

    public async Task<bool> Hand(int actor,int groupId,bool raised)
    {
        await gate.Mutex.WaitAsync();
        try
        {
            var access=await GroupAccess(actor,groupId);
            if(access is null || access.Value.Host) return false;
            var room=access.Value.Room;
            var me=await db.MediaParticipants.SingleOrDefaultAsync(p=>p.MediaRoomId==room.MediaRoomId && p.UserId==actor);
            if(me is null) return false;
            var connected=await Provider.ListParticipants(new ListParticipantsRequest {Room=room.RoomKey});
            if(!connected.Participants.Any(p=>p.Identity==me.ParticipantKey)) return false;
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var last=await (from e in db.MediaModerationEvents
                            join p in db.MediaParticipants on e.TargetParticipantId equals p.MediaParticipantId
                            join r in db.MediaRooms on e.MediaRoomId equals r.MediaRoomId
                            where r.GroupSessionId==groupId && p.UserId==actor && e.Outcome=="Succeeded" &&
                              (e.Action=="RaiseHand" || e.Action=="LowerHand")
                            orderby e.MediaModerationEventId descending select e.Action).FirstOrDefaultAsync();
            if((last=="RaiseHand")==raised) return false;
            var key=Guid.NewGuid(); var action=raised?"RaiseHand":"LowerHand";
            db.MediaModerationEvents.AddRange(
                new MediaModerationEvent {MediaRoomId=room.MediaRoomId,ActorUserId=actor,TargetParticipantId=me.MediaParticipantId,Action=action,Outcome="Requested",OperationKey=key},
                new MediaModerationEvent {MediaRoomId=room.MediaRoomId,ActorUserId=actor,TargetParticipantId=me.MediaParticipantId,Action=action,Outcome="Succeeded",OperationKey=key});
            await db.SaveChangesAsync(); await tx.CommitAsync(); return true;
        }
        catch(Exception ex) { log.LogWarning("Hand operation failed: {Type}",ex.GetType().Name); return false; }
        finally { gate.Mutex.Release(); }
    }

    public async Task<bool> Mute(int actor,int groupId,string targetKey)
    {
        if(targetKey.Length!=64) return false;
        await gate.Mutex.WaitAsync();
        try
        {
            var access=await GroupAccess(actor,groupId);
            if(access is null || !access.Value.Host) return false;
            var room=access.Value.Room;
            var target=await db.MediaParticipants.SingleOrDefaultAsync(p=>p.MediaRoomId==room.MediaRoomId &&
                p.ParticipantKey==targetKey && p.UserId!=actor);
            if(target is null) return false;
            var connected=await Provider.ListParticipants(new ListParticipantsRequest {Room=room.RoomKey});
            var participant=connected.Participants.SingleOrDefault(p=>p.Identity==target.ParticipantKey);
            if(participant is null) return false;
            var key=Guid.NewGuid();
            MediaModerationEvent Event(string outcome)=>new() {MediaRoomId=room.MediaRoomId,ActorUserId=actor,
                TargetParticipantId=target.MediaParticipantId,Action="Mute",Outcome=outcome,OperationKey=key};
            db.MediaModerationEvents.Add(Event("Requested")); await db.SaveChangesAsync();
            bool success=false;
            try
            {
                foreach(var track in participant.Tracks.Where(t=>t.Source==TrackSource.Microphone && !t.Muted))
                {
                    var result=await Provider.MutePublishedTrack(new MuteRoomTrackRequest {
                        Room=room.RoomKey,Identity=target.ParticipantKey,TrackSid=track.Sid,Muted=true});
                    if(result.Track is null || !result.Track.Muted) throw new InvalidOperationException("Mute not confirmed");
                }
                var updated=await Provider.GetParticipant(new RoomParticipantIdentity {Room=room.RoomKey,Identity=target.ParticipantKey});
                success=updated.Tracks.Where(t=>t.Source==TrackSource.Microphone).All(t=>t.Muted);
            }
            catch { success=false; }
            db.MediaModerationEvents.Add(Event(success?"Succeeded":"Failed")); await db.SaveChangesAsync();
            return success;
        }
        catch(Exception ex) { log.LogWarning("Mute operation failed: {Type}",ex.GetType().Name); return false; }
        finally { gate.Mutex.Release(); }
    }

    public async Task<bool> RemoveGroup(int actor,int groupId,string key)
    {
        // Resolve the opaque key inside the current authorized room. Remove revalidates under the gate.
        var room=await Current(null,groupId);
        if(room is null) return false;
        var id=await db.MediaParticipants.Where(p=>p.MediaRoomId==room.MediaRoomId && p.ParticipantKey==key)
            .Select(p=>(long?)p.MediaParticipantId).SingleOrDefaultAsync();
        return id is not null && await Remove(actor,null,groupId,id.Value);
    }
}
