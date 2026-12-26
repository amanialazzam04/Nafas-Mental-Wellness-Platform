using System.Data;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Nafas.Models;

namespace Nafas.Data;

public sealed partial class MediaRoomOperations
{
    public bool WebhooksEnabled => Enabled;
    private async Task LockAttendance()
    {
        await using var command=db.Database.GetDbConnection().CreateCommand();
        command.Transaction=db.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText="DECLARE @result int; EXEC @result=sys.sp_getapplock @Resource=N'NafasMediaAttendance', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; SELECT @result";
        int result=Convert.ToInt32(await command.ExecuteScalarAsync());
        if(result<0) throw new InvalidOperationException("Attendance lock unavailable");
    }

    // The caller has verified the signed raw body. Store only identifiers and
    // provider timestamps, never the body or authorization header.
    public async Task<bool> ApplyWebhook(WebhookEvent ev)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(ev.Id) || ev.Id.Length>100 ||
            string.IsNullOrWhiteSpace(ev.Room?.Name) || ev.Room.Name.Length>64 ||
            ev.CreatedAt<=0 || ev.CreatedAt>DateTimeOffset.UtcNow.AddSeconds(30).ToUnixTimeSeconds()) return false;
        if(ev.Event is not ("room_started" or "room_finished" or "participant_joined" or "participant_left" or "participant_connection_aborted"))
            return true;
        DateTime occurred;
        try { occurred=DateTimeOffset.FromUnixTimeSeconds(ev.CreatedAt).UtcDateTime; }
        catch(ArgumentOutOfRangeException) { return false; }

        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Serialize event replay and provider reconciliation across processes.
        await LockAttendance();
        var room=await db.MediaRooms.SingleOrDefaultAsync(r=>r.RoomKey==ev.Room.Name);
        if(room is null || room.StartedAt is null || occurred<room.StartedAt.Value.AddSeconds(-1) ||
            (ev.Event!="room_finished" && occurred>room.EndsAt.UtcDateTime.AddSeconds(1)) ||
            (ev.Event=="participant_joined" && room.EndedAt is DateTime closed && occurred>closed)) return false;
        bool participantEvent=ev.Event.StartsWith("participant_",StringComparison.Ordinal);
        MediaParticipant? person=null;
        string? sid=null;
        if(participantEvent)
        {
            sid=ev.Participant?.Sid;
            var key=ev.Participant?.Identity;
            if(string.IsNullOrWhiteSpace(sid) || sid.Length>64 || string.IsNullOrWhiteSpace(key) || key.Length>64) return false;
            person=await db.MediaParticipants.SingleOrDefaultAsync(p=>p.MediaRoomId==room.MediaRoomId && p.ParticipantKey==key);
            if(person is null) return false;
        }
        var row=await db.MediaWebhookEvents.SingleOrDefaultAsync(x=>x.ProviderEventId==ev.Id);
        if(row is not null && (row.MediaRoomId!=room.MediaRoomId || row.EventType!=ev.Event ||
            row.MediaParticipantId!=person?.MediaParticipantId || row.ProviderParticipantSid!=sid)) return false;
        if(row is null)
        {
            row=new MediaWebhookEvent {ProviderEventId=ev.Id,MediaRoomId=room.MediaRoomId,
                MediaParticipantId=person?.MediaParticipantId,ProviderParticipantSid=sid,
                EventType=ev.Event,OccurredAt=occurred,ProcessingStatus="Received"};
            db.MediaWebhookEvents.Add(row);
            await db.SaveChangesAsync();
        }
        else if(row.OccurredAt!=occurred) return false;
        if(row.ProcessingStatus!="Processed")
        {
            // A provider finish can also mean a technical restart or an idle
            // room timeout. Recover checks the current provider state and SQL
            // eligibility before retiring or rotating the room. Explicit end
            // and expiry remain authoritative in the existing lifecycle.
            if(person is null || ev.Event=="participant_connection_aborted")
            {
                row.ProcessingStatus="Processed"; row.ProcessedAt=await Now();
            }
            else await ReplayAttendance(person.MediaParticipantId);
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return true;
    }

    // Replay only verified provider events. A leave without its join stays
    // deferred. A second identity must not close an earlier unknown interval.
    private async Task ReplayAttendance(long participantId)
    {
        var events=await db.MediaWebhookEvents.Where(e=>e.MediaParticipantId==participantId &&
            (e.EventType=="participant_joined" || e.EventType=="participant_left"))
            .OrderBy(e=>e.OccurredAt).ThenBy(e=>e.EventType=="participant_joined" ? 0 : 1)
            .ThenBy(e=>e.MediaWebhookEventId).ToListAsync();
        var intervals=await db.MediaAttendanceIntervals.Where(i=>i.MediaParticipantId==participantId).ToListAsync();
        var now=await Now();
        // A provider snapshot may have established the join before its webhook
        // arrived. A signed leave for that same SID can close that interval.
        foreach(var leave in events.Where(e=>e.EventType=="participant_left"))
        {
            var known=intervals.Where(i=>i.ProviderParticipantSid==leave.ProviderParticipantSid &&
                i.JoinedAt<=leave.OccurredAt && i.LeftAt==null).OrderByDescending(i=>i.JoinedAt).FirstOrDefault();
            if(known is null) continue;
            known.LeftAt=leave.OccurredAt; known.LeaveReason="Left";
            leave.ProcessingStatus="Processed";leave.ProcessedAt=now;
        }
        var joins=events.Where(e=>e.EventType=="participant_joined").ToList();
        foreach(var join in joins)
        {
            var sid=join.ProviderParticipantSid!;
            // A provider may reuse a SID after a reconnect. Match the join
            // boundary, not just the SID. Snapshot joins have millisecond precision.
            var interval=intervals.Where(i=>i.ProviderParticipantSid==sid &&
                i.JoinedAt>=join.OccurredAt && i.JoinedAt<join.OccurredAt.AddSeconds(1))
                .OrderByDescending(i=>i.JoinedAt).FirstOrDefault();
            var next=joins.Where(j=>j.ProviderParticipantSid==sid && j.OccurredAt>join.OccurredAt)
                .Select(j=>(DateTime?)j.OccurredAt).FirstOrDefault();
            var leave=events.FirstOrDefault(e=>e.EventType=="participant_left" &&
                e.ProviderParticipantSid==sid && e.OccurredAt>=join.OccurredAt &&
                (next==null || e.OccurredAt<next));
            if(interval is null)
            {
                DateTime? end=leave?.OccurredAt;
                bool overlap=intervals.Any(i=>(end is null || i.JoinedAt<end) &&
                    (i.LeftAt is null || i.LeftAt>join.OccurredAt));
                if(!overlap)
                {
                    interval=new MediaAttendanceInterval {MediaParticipantId=participantId,ProviderParticipantSid=sid,
                        JoinedAt=join.OccurredAt,LeftAt=end,LeaveReason=end.HasValue?"Left":null};
                    db.MediaAttendanceIntervals.Add(interval);intervals.Add(interval);
                }
            }
            else if(interval.LeftAt is null && leave is not null && leave.OccurredAt>=interval.JoinedAt)
            {
                interval.LeftAt=leave.OccurredAt;interval.LeaveReason="Left";
            }
            join.ProcessingStatus=interval is null?"Deferred":"Processed";
            join.ProcessedAt=interval is null?null:now;
            if(leave is not null)
            {
                bool closed=interval?.LeftAt is not null && interval.LeftAt==leave.OccurredAt;
                leave.ProcessingStatus=closed?"Processed":"Deferred";leave.ProcessedAt=closed?now:null;
            }
        }
        foreach(var leave in events.Where(e=>e.EventType=="participant_left" && e.ProcessingStatus!="Processed"))
        { leave.ProcessingStatus="Deferred";leave.ProcessedAt=null; }
    }

    // A current provider snapshot can prove a current connection and its
    // provider-supplied join time. Absence cannot prove a historical leave time.
    public async Task ReconcileAttendance()
    {
        if(!Enabled || !gate.Ready) return;
        await gate.Mutex.WaitAsync();
        try
        {
            var now=await Now();
            var rooms=await db.MediaRooms.AsNoTracking().Where(r=>r.IsCurrent && r.State=="Live" && r.EndsAt>now).ToListAsync();
            foreach(var room in rooms)
            {
                int owner=room.TherapistSessionId is int sid
                    ? await db.TherapistSessions.Where(s=>s.TherapistSessionId==sid).Select(s=>s.ConsultationRequest.TherapistUserId).SingleAsync()
                    : await db.GroupSessions.Where(g=>g.GroupSessionId==room.GroupSessionId).Select(g=>g.TherapistUserId).SingleAsync();
                if(await Eligible(owner,room.TherapistSessionId,room.GroupSessionId,now) is null) continue;
                var snapshot=await Provider.ListParticipants(new ListParticipantsRequest {Room=room.RoomKey});
                foreach(var p in snapshot.Participants)
                {
                    if(p.State!=ParticipantInfo.Types.State.Active || p.JoinedAtMs<=0 || string.IsNullOrEmpty(p.Sid)) continue;
                    var user=await db.MediaParticipants.AsNoTracking().SingleOrDefaultAsync(x=>x.MediaRoomId==room.MediaRoomId && x.ParticipantKey==p.Identity);
                    if(user is null || await Eligible(user.UserId,room.TherapistSessionId,room.GroupSessionId,now) is null) continue;
                    DateTime joined;
                    try { joined=DateTimeOffset.FromUnixTimeMilliseconds(p.JoinedAtMs).UtcDateTime; } catch(ArgumentOutOfRangeException) {continue;}
                    if(joined<room.StartedAt || joined>now || joined>=room.EndsAt.UtcDateTime) continue;
                    await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                    await LockAttendance();
                    var exists=await db.MediaAttendanceIntervals.AnyAsync(i=>i.MediaParticipantId==user.MediaParticipantId &&
                        (i.ProviderParticipantSid==p.Sid || i.LeftAt==null || i.LeftAt>joined));
                    if(!exists)
                    {
                        db.MediaAttendanceIntervals.Add(new MediaAttendanceInterval {MediaParticipantId=user.MediaParticipantId,
                            ProviderParticipantSid=p.Sid,JoinedAt=joined});
                        await db.SaveChangesAsync();
                    }
                    await tx.CommitAsync();
                }
            }
        }
        catch(Exception ex) { log.LogWarning("Attendance reconciliation unavailable: {Type}",ex.GetType().Name); }
        finally { gate.Mutex.Release(); }
    }
}
