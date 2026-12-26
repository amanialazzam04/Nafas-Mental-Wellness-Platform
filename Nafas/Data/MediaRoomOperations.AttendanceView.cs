using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public sealed partial class MediaRoomOperations
{
    public static TimeSpan VerifiedDuration(IEnumerable<MediaAttendanceInterval> spans)
    {
        // Union of closed provider intervals, including intervals from rotated rooms.
        var merged=new List<(DateTime Start,DateTime End)>();
        foreach(var span in spans.Where(i=>i.LeftAt.HasValue).OrderBy(i=>i.JoinedAt))
        {
            var a=span.JoinedAt;
            var b=span.LeftAt!.Value;
            if(b<a) continue;
            if(merged.Count>0 && a<=merged[^1].End)
                merged[^1]=(merged[^1].Start,b>merged[^1].End?b:merged[^1].End);
            else merged.Add((a,b));
        }
        return TimeSpan.FromTicks(merged.Sum(s=>(s.End-s.Start).Ticks));
    }

    public async Task<AttendancePage?> Attendance(int actor,int? session,int? group)
    {
        if((session is null)==(group is null)) return null;
        var user=await db.Users.AsNoTracking().Include(u=>u.Role)
            .SingleOrDefaultAsync(u=>u.UserId==actor && u.AccountStatus=="Active");
        if(user is null) return null;
        int therapist; int? beneficiary=null; DateTimeOffset start,end;
        if(session is int sid)
        {
            var s=await db.TherapistSessions.AsNoTracking().Include(x=>x.ConsultationRequest)
                .SingleOrDefaultAsync(x=>x.TherapistSessionId==sid);
            if(s is null) return null;
            therapist=s.ConsultationRequest.TherapistUserId;
            beneficiary=Beneficiary(s.ConsultationRequest);
            start=s.SessionStartAt;end=s.SessionEndAt;
        }
        else
        {
            var g=await db.GroupSessions.AsNoTracking().SingleOrDefaultAsync(g=>g.GroupSessionId==group);
            if(g is null) return null;
            therapist=g.TherapistUserId;start=g.StartsAt;end=g.EndsAt;
            if(actor!=therapist && !await db.GroupSessionParticipations.AnyAsync(p=>
                p.GroupSessionId==group && p.PersonalUserId==actor)) return null;
        }
        bool host=actor==therapist && user.Role.RoleName=="Therapist" &&
            await TherapistPricingOperations.ApprovedApplicationAsync(db,actor) is not null;
        bool self=group is not null ? user.Role.RoleName=="Personal User" :
            actor==beneficiary && user.Role.RoleName is "Personal User" or "Family Member";
        if(!host && !self) return null;
        if(session is not null && self)
        {
            var request=await db.TherapistSessions.Where(s=>s.TherapistSessionId==session)
                .Select(s=>s.ConsultationRequest).SingleAsync();
            if(!await ConsultationOperations.CanProgressForCareAsync(db,request)) return null;
        }
        var rooms=await db.MediaRooms.AsNoTracking().Where(r=>r.TherapistSessionId==session &&
            r.GroupSessionId==group).ToListAsync();
        var ids=rooms.Select(r=>r.MediaRoomId).ToArray();
        var people=await db.MediaParticipants.AsNoTracking().Where(p=>ids.Contains(p.MediaRoomId) &&
            (host || p.UserId==actor)).ToListAsync();
        // A SQL interval alone cannot prove that a participant is still connected.
        // Only report current presence from a fresh provider snapshot.
        var presence=new Dictionary<long,bool?>();
        foreach(var room in rooms)
        {
            var members=people.Where(p=>p.MediaRoomId==room.MediaRoomId).ToList();
            if(!room.IsCurrent || room.State!="Live")
            {
                foreach(var p in members) presence[p.MediaParticipantId]=false;
                continue;
            }
            try
            {
                if(!Enabled || !gate.Ready) throw new InvalidOperationException();
                var snapshot=await Provider.ListParticipants(new Livekit.Server.Sdk.Dotnet.ListParticipantsRequest {Room=room.RoomKey});
                foreach(var p in members) presence[p.MediaParticipantId]=snapshot.Participants.Any(x=>
                    x.Identity==p.ParticipantKey && x.State==Livekit.Server.Sdk.Dotnet.ParticipantInfo.Types.State.Active);
            }
            catch(Exception)
            {
                foreach(var p in members) presence[p.MediaParticipantId]=null;
            }
        }
        var pids=people.Select(p=>p.MediaParticipantId).ToArray();
        var intervals=await db.MediaAttendanceIntervals.AsNoTracking().Where(i=>pids.Contains(i.MediaParticipantId)).ToListAsync();
        var pending=await db.MediaWebhookEvents.AsNoTracking().Where(e=>e.MediaParticipantId!=null &&
            pids.Contains(e.MediaParticipantId.Value) && e.ProcessingStatus=="Deferred")
            .Select(e=>e.MediaParticipantId!.Value).Distinct().ToListAsync();
        var summaries=new List<AttendancePerson>();
        foreach(var person in people.GroupBy(p=>p.UserId))
        {
            var pkeys=person.Select(p=>p.MediaParticipantId).ToArray();
            var spans=intervals.Where(i=>pkeys.Contains(i.MediaParticipantId)).OrderBy(i=>i.JoinedAt).ToList();
            if(spans.Count==0 && !pending.Any(pkeys.Contains)) continue;
            var duration=VerifiedDuration(spans);
            bool? connected=pkeys.Any(k=>presence.GetValueOrDefault(k)==true) ? true :
                pkeys.Any(k=>presence.GetValueOrDefault(k)==null) ? null : false;
            string label=host && group is not null ? person.First().DisplayAlias :
                person.Key==actor ? "You" : person.Key==therapist ? "Therapist" : "Participant";
            summaries.Add(new(label,spans.Count==0?null:DateTime.SpecifyKind(spans.Min(i=>i.JoinedAt),DateTimeKind.Utc),
                spans.Where(i=>i.LeftAt.HasValue && i.LeftAt>=i.JoinedAt)
                    .Select(i=>(DateTime?)DateTime.SpecifyKind(i.LeftAt!.Value,DateTimeKind.Utc)).Max(),duration,spans.Count,
                spans.Any(i=>i.LeftAt==null),pending.Any(pkeys.Contains)||spans.Any(i=>i.LeftAt==null),connected));
        }
        var starts=rooms.Where(r=>r.StartedAt.HasValue).Select(r=>r.StartedAt!.Value).ToList();
        var ends=rooms.Where(r=>r.EndedAt.HasValue).Select(r=>r.EndedAt!.Value).ToList();
        return new(group is null?"Individual":"Group",start,end,starts.Count==0?null:starts.Min(),
            ends.Count==0?null:ends.Max(),summaries,host?(group is null?"/Therapist/Sessions":"/Therapist/GroupSessions"):
            user.Role.RoleName=="Family Member"?"/Family/Consultations":"/Personal/Session");
    }
}
