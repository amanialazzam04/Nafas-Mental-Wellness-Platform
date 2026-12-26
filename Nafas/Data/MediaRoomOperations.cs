using System.Data;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Livekit.Server.Sdk.Dotnet;
using Nafas.Models;

namespace Nafas.Data;

// One local MVC process coordinates provider operations. SQL locks and unique
// indexes also protect room creation and authorization against concurrent writes.
public sealed class MediaAccessGate
{
    public SemaphoreSlim Mutex { get; } = new(1, 1);
    public volatile bool Ready;
}

public sealed record MediaWaitingPage(int? SessionId, int? GroupId, string Title, DateTimeOffset Start,
    DateTimeOffset End, string State, bool CanStart, bool CanJoin, bool CanEnd, string ReturnUrl);

public sealed partial class MediaRoomOperations
{
    private readonly NafasDbContext db;
    private readonly IConfiguration config;
    private readonly IWebHostEnvironment env;
    private readonly MediaAccessGate gate;
    private readonly HttpClient http;
    private readonly ILogger<MediaRoomOperations> log;
    public MediaRoomOperations(NafasDbContext db, IConfiguration config, IWebHostEnvironment env,
        MediaAccessGate gate, IHttpClientFactory clients, ILogger<MediaRoomOperations> log)
    { this.db=db; this.config=config; this.env=env; this.gate=gate; this.log=log; http=clients.CreateClient("LiveKit"); }
    // There is no trusted real-payment verifier in this phase. Keep media
    // access confined to the explicitly isolated demonstration environment.
    private bool Enabled => env.IsEnvironment("NafasDemo") && DemoPaymentOperations.IsDemoDatabase(db) &&
        config["Payment:Mode"]=="Demo" &&
        config.GetValue<bool>("LiveKit:Enabled") &&
        !string.IsNullOrWhiteSpace(config["LiveKit:ApiSecret"]) &&
        config["LiveKit:InternalUrl"]=="http://127.0.0.1:7880" && config["LiveKit:Url"]=="wss://localhost:7889";
    private RoomServiceClient Provider => new(config["LiveKit:InternalUrl"]!, config["LiveKit:ApiKey"]!,
        config["LiveKit:ApiSecret"]!, http);
    private static string Key() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private Task<DateTime> Now() => db.Database.SqlQuery<DateTime>($"SELECT SYSUTCDATETIME() AS Value").SingleAsync();
    private static int Beneficiary(ConsultationRequest r) => r.PersonalUserId ?? r.RequesterUserId;
    private async Task<(DateTimeOffset Start, DateTimeOffset End, int Therapist, bool IsTherapist, string Title, bool Group)?> Eligible(
        int actor, int? session, int? group, DateTime now)
    {
        if ((session is null)==(group is null)) return null;
        var user=await db.Users.AsNoTracking().Include(u=>u.Role).SingleOrDefaultAsync(u=>u.UserId==actor && u.AccountStatus=="Active");
        if(user is null || user.Role.RoleName is not ("Personal User" or "Family Member" or "Therapist")) return null;
        int therapist; DateTimeOffset start,end; string title; bool isGroup=group!=null;
        if(session is int sid)
        {
            var s=await db.TherapistSessions.AsNoTracking().Include(x=>x.ConsultationRequest)
                .SingleOrDefaultAsync(x=>x.TherapistSessionId==sid && x.SessionStatus=="Scheduled" && x.AppointmentProposalId!=null);
            if(s is null) return null;
            var r=s.ConsultationRequest; therapist=r.TherapistUserId; start=s.SessionStartAt; end=s.SessionEndAt;
            title="Individual consultation";
            if(r.RequestStatus!="Accepted" || r.PreferredFormat!="Online" ||
               !await db.AppointmentProposals.AnyAsync(p=>p.ProposalId==s.AppointmentProposalId &&
                   p.ConsultationRequestId==r.ConsultationRequestId && p.TherapistUserId==therapist &&
                   p.StartsAt==s.SessionStartAt && p.EndsAt==s.SessionEndAt) ||
               await db.AppointmentDecisionHistories.Where(d=>d.ProposalId==s.AppointmentProposalId &&
                   d.ActorUserId==Beneficiary(r)).OrderByDescending(d=>d.DecisionId)
                   .Select(d=>d.Decision).FirstOrDefaultAsync()!="Approved" ||
               !await ConsultationOperations.CanProgressForCareAsync(db,r) ||
               (actor!=therapist && actor!=Beneficiary(r)) ||
               (actor!=therapist && user.Role.RoleName!=(r.PersonalUserId==null ? "Family Member" : "Personal User"))) return null;
            // The existing confirmation workflow currently supports verified demo payments only.
            if(!DemoAllowed() || !await db.Payments.AnyAsync(p=>p.ConsultationRequestId==r.ConsultationRequestId &&
                p.PayingUserId==r.RequesterUserId && p.Status=="Verified" && p.VerifiedAt!=null &&
                p.ProviderReference!=null && p.ProviderReference.StartsWith("DEMO-") &&
                p.Amount==r.PriceAmountSnapshot && p.Currency==r.PriceCurrencySnapshot &&
                db.AuditLogs.Any(a=>a.EntityType=="Payment" && a.EntityId==p.PaymentId.ToString() &&
                    a.ActorUserId==p.PayingUserId && a.ActionCode=="payment.demo.verified") &&
                !db.Refunds.Any(f=>f.PaymentId==p.PaymentId && f.Status!="Rejected"))) return null;
        }
        else
        {
            var g=await db.GroupSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.GroupSessionId==group &&
                x.PublicationStatus=="Approved" && x.LifecycleStatus=="Open" && x.AudioOnly && !x.CameraRequired);
            if(g is null) return null;
            if(g.PriceProposalId is not int priceId ||
                !await db.TherapistPriceProposals.AnyAsync(p=>p.PriceProposalId==priceId &&
                    p.TherapistUserId==g.TherapistUserId && p.ServiceType=="Group" &&
                    p.Amount==g.Price && p.Currency==g.Currency) ||
                await db.TherapistPriceReviewHistories.Where(h=>h.PriceProposalId==priceId)
                    .OrderByDescending(h=>h.PriceReviewId).Select(h=>h.Decision).FirstOrDefaultAsync()!="Approved") return null;
            therapist=g.TherapistUserId; start=g.StartsAt; end=g.EndsAt; title=g.Title;
            if(actor!=therapist)
            {
                if(user.Role.RoleName!="Personal User" || !await PersonalFinanceOperations.TrustedPaidAsync(db,actor,"Personal",now) ||
                   !DemoAllowed() || !await db.GroupSessionParticipations.AnyAsync(p=>p.GroupSessionId==group &&
                     p.PersonalUserId==actor && p.Status=="Reserved" &&
                     db.Payments.Any(pay=>pay.GroupParticipationId==p.ParticipationId && pay.PayingUserId==actor &&
                        pay.Status=="Verified" && pay.VerifiedAt!=null && pay.ProviderReference!=null &&
                        pay.ProviderReference.StartsWith("DEMO-") && pay.Amount==g.Price && pay.Currency==g.Currency &&
                        db.AuditLogs.Any(a=>a.EntityType=="Payment" && a.EntityId==pay.PaymentId.ToString() &&
                           a.ActorUserId==actor && a.ActionCode=="payment.demo.verified") &&
                        !db.Refunds.Any(f=>f.PaymentId==pay.PaymentId && f.Status!="Rejected"))) ||
                   await db.GroupSessionParticipations.CountAsync(p=>p.GroupSessionId==group && p.Status=="Reserved")>g.Capacity) return null;
            }
        }
        if(await TherapistPricingOperations.ApprovedApplicationAsync(db,therapist) is null ||
            (actor==therapist && user.Role.RoleName!="Therapist") || end.UtcDateTime<=now ||
            start.UtcDateTime.AddMinutes(-10)>now) return null;
        if(await db.AuditLogs.AnyAsync(a=>a.ActionCode=="media.access.removed" &&
            a.EntityType==(isGroup ? "MediaGroup" : "MediaIndividual") &&
            a.EntityId==(isGroup ? group!.Value.ToString() : session!.Value.ToString()) &&
            a.Reason==actor.ToString())) return null;
        return (start,end,therapist,actor==therapist,title,isGroup);
    }
    private bool DemoAllowed() => env.IsEnvironment("NafasDemo") && config["Payment:Mode"]=="Demo" &&
        DemoPaymentOperations.IsDemoDatabase(db);
    private Task<MediaRoom?> Current(int? session,int? group) => db.MediaRooms.SingleOrDefaultAsync(r=>
        r.IsCurrent && r.TherapistSessionId==session && r.GroupSessionId==group);
    private Task<bool> WasClosed(int? session,int? group) => db.MediaRooms.AnyAsync(r=>
        r.TherapistSessionId==session && r.GroupSessionId==group && !r.IsCurrent &&
        !db.AuditLogs.Any(a=>a.ActionCode=="media.room.rotated" && a.EntityType=="MediaRoom" &&
            a.EntityId==r.MediaRoomId.ToString()));
    public async Task MarkAvailable(int actor, IEnumerable<SessionRow> sessions)
    {
        foreach(var session in sessions)
            session.CanOpenMedia=await Page(actor,session.Id,null) is not null;
    }
    public async Task<MediaWaitingPage?> Page(int actor,int? session,int? group)
    {
        if(!Enabled || !gate.Ready) return null;
        var now=await Now(); var access=await Eligible(actor,session,group,now); if(access is null) return null;
        var a=access.Value; var room=await Current(session,group);
        if(room!=null && (room.StartsAt.UtcDateTime!=a.Start.UtcDateTime || room.EndsAt.UtcDateTime!=a.End.UtcDateTime)) return null;
        if((room!=null && room.State is "Ended" or "Cancelled") || await WasClosed(session,group)) return null;
        return new(session,group,a.Title,a.Start,a.End,room?.State??"Waiting",
            a.IsTherapist && now>=a.Start.UtcDateTime && room?.State!="Live",
            room?.State=="Live" && now>=a.Start.UtcDateTime,
            a.IsTherapist && room?.State=="Live",
            a.IsTherapist ? "/Therapist/Dashboard" : group!=null ? "/Personal/Dashboard" :
                (await db.Users.Where(u=>u.UserId==actor).Select(u=>u.Role.RoleName).SingleAsync())=="Family Member" ? "/Family/Dashboard" : "/Personal/Dashboard");
    }
    public async Task<bool> Start(int actor,int? session,int? group)
    {
        if(!Enabled || !gate.Ready) return false;
        await gate.Mutex.WaitAsync();
        try
        {
            if(!gate.Ready) return false;
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var now=await Now(); var access=await Eligible(actor,session,group,now);
            if(access is null || !access.Value.IsTherapist || now<access.Value.Start.UtcDateTime) return false;
            var a=access.Value; var r=await Current(session,group);
            if(r!=null && (r.StartsAt.UtcDateTime!=a.Start.UtcDateTime || r.EndsAt.UtcDateTime!=a.End.UtcDateTime)) return false;
            if(r?.State=="Live") return true;
            if(r!=null || await WasClosed(session,group)) return false;
            r=new MediaRoom { TherapistSessionId=session,GroupSessionId=group,RoomKey=Key(),
                OpensAt=a.Start.AddMinutes(-10),StartsAt=a.Start,EndsAt=a.End,State="Waiting",IsCurrent=true };
            db.MediaRooms.Add(r); await db.SaveChangesAsync(); await tx.CommitAsync(); await tx.DisposeAsync();
            // Persist the key before creating the provider room so recovery can find it.
            try
            {
                await Provider.CreateRoom(new CreateRoomRequest {Name=r.RoomKey, MaxParticipants=(uint)(group is int gid ?
                    (await db.GroupSessions.Where(g=>g.GroupSessionId==gid).Select(g=>(int)g.Capacity).SingleAsync())+1 : 2)});
                // Recheck after the provider call; a cancellation or suspension may
                // have occurred while the provider was creating the room.
                await using var activation=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var activationTime=await Now();
                if(await Eligible(actor,session,group,activationTime) is null || activationTime>=r.EndsAt.UtcDateTime)
                    throw new InvalidOperationException("Authorization changed");
                r.State="Live";r.StartedAt=activationTime;await db.SaveChangesAsync();await activation.CommitAsync();
                return true;
            }
            catch { gate.Ready=false; return false; }
        }
        finally { gate.Mutex.Release(); }
    }
    public async Task<object?> Token(int actor,int? session,int? group)
    {
        if(!Enabled || !gate.Ready) return null;
        await gate.Mutex.WaitAsync();
        try
        {
            if(!gate.Ready) return null;
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var now=await Now(); var access=await Eligible(actor,session,group,now);
            var r=await Current(session,group);
            if(access is null || r?.State!="Live" || now<r.StartsAt.UtcDateTime || now>=r.EndsAt.UtcDateTime) return null;
            var a=access.Value;
            if(r.StartsAt.UtcDateTime!=a.Start.UtcDateTime || r.EndsAt.UtcDateTime!=a.End.UtcDateTime) return null;
            var p=await db.MediaParticipants.SingleOrDefaultAsync(x=>x.MediaRoomId==r.MediaRoomId && x.UserId==actor);
            if(p is null)
            {
                // Anonymous alias avoids disclosing any profile data. Therapist professional display name
                // is selected only for the responsible therapist.
                string alias=a.IsTherapist || !a.Group ? (await db.Users.Where(u=>u.UserId==actor).Select(u=>u.DisplayName).SingleAsync()) :
                    a.Group ? (await db.GroupSessionParticipations.Where(x=>x.GroupSessionId==group && x.PersonalUserId==actor &&
                        x.Status=="Reserved").Select(x=>x.Nickname).SingleAsync()) : "Participant";
                if(string.IsNullOrWhiteSpace(alias) || alias.Length>80) return null;
                if(!a.Group && (alias.Contains('@') || alias.Any(char.IsControl)))
                    alias=a.IsTherapist ? "Therapist" : "Participant";
                if(a.Group && !a.IsTherapist)
                {
                    var privateName=await db.Users.Where(u=>u.UserId==actor).Select(u=>u.DisplayName).SingleAsync();
                    if(alias.Contains('@') || string.Equals(alias.Trim(),privateName,StringComparison.OrdinalIgnoreCase) ||
                        alias.Any(char.IsControl)) return null;
                }
                p=new MediaParticipant {MediaRoomId=r.MediaRoomId,UserId=actor,ParticipantKey=Key(),DisplayAlias=alias};
                db.MediaParticipants.Add(p);await db.SaveChangesAsync();
            }
            // Confirm provider room exists. Never auto-create on a join token.
            var rooms=await Provider.ListRooms(new ListRoomsRequest {Names={r.RoomKey}});
            if(!rooms.Rooms.Any(x=>x.Name==r.RoomKey)) return null;
            var grants=new VideoGrants { RoomJoin=true,Room=r.RoomKey,CanSubscribe=true,CanPublish=true,
                CanPublishData=false,RoomAdmin=false,RoomCreate=false,RoomList=false,RoomRecord=false,CanUpdateOwnMetadata=false };
            grants.CanPublishSources.Add("microphone");
            if(!a.Group) grants.CanPublishSources.Add("camera");
            var ttl=TimeSpan.FromSeconds(Math.Min(120,Math.Max(1,(r.EndsAt.UtcDateTime-now).TotalSeconds)));
            var token=new AccessToken(config["LiveKit:ApiKey"]!,config["LiveKit:ApiSecret"]!)
                .WithIdentity(p.ParticipantKey).WithName(p.DisplayAlias).WithTtl(ttl).WithGrants(grants).ToJwt();
            await tx.CommitAsync();
            return new { token, url=config["LiveKit:Url"] };
        }
        catch(Exception ex) { gate.Ready=false; log.LogWarning("Media token access blocked: {ErrorType}",ex.GetType().Name); return null; }
        finally { gate.Mutex.Release(); }
    }
    private async Task CloseProvider(MediaRoom r)
    {
        var issued=await db.MediaParticipants.AsNoTracking().Where(p=>p.MediaRoomId==r.MediaRoomId)
            .Select(p=>p.ParticipantKey).ToListAsync();
        try
        {
            var participants=await Provider.ListParticipants(new ListParticipantsRequest {Room=r.RoomKey});
            issued.AddRange(participants.Participants.Select(p=>p.Identity));
        }
        catch(Exception ex) { log.LogWarning("Participant listing failed before room closure: {Type}",ex.GetType().Name); }
        bool removalIncomplete=false;
        foreach(var key in issued.Distinct())
        {
            // Removal/revocation is best effort on self-hosted LiveKit. Even if
            // it fails, retiring the room key must still attempt room deletion.
            try
            {
                await Provider.RemoveParticipant(new RoomParticipantIdentity {Room=r.RoomKey,Identity=key,
                    RevokeTokenTs=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+1});
            }
            catch(Exception ex)
            {
                removalIncomplete=true;
                log.LogWarning("Participant removal failed before room closure: {Type}",ex.GetType().Name);
            }
        }
        await Provider.DeleteRoom(new DeleteRoomRequest {Room=r.RoomKey});
        var rooms=await Provider.ListRooms(new ListRoomsRequest {Names={r.RoomKey}});
        if(rooms.Rooms.Any(x=>x.Name==r.RoomKey)) throw new InvalidOperationException("Room still present");
        if(removalIncomplete)
        {
            log.LogWarning("Media room deletion confirmed, but one or more participant removals were not confirmed.");
            throw new InvalidOperationException("Participant removal incomplete; room retired");
        }
    }
    // Reconcile on startup and periodically. On restart retire every old key before
    // accepting new joins. A failed provider operation leaves the gate closed.
    public async Task Recover(bool startup)
    {
        if(!Enabled) return;
        await gate.Mutex.WaitAsync();
        if(startup) gate.Ready=false;
        try
        {
            var now=await Now();
            var rooms=await db.MediaRooms.AsNoTracking().ToListAsync();
            // Persist invalidation before contacting the provider. A provider
            // outage must not make a later reactivation revive an old key.
            foreach(var r in rooms.Where(x=>x.IsCurrent && x.State is "Waiting" or "Live"))
            {
                int therapist=r.TherapistSessionId is int sid ?
                    await db.TherapistSessions.Where(s=>s.TherapistSessionId==sid).Select(s=>s.ConsultationRequest.TherapistUserId).SingleAsync() :
                    await db.GroupSessions.Where(g=>g.GroupSessionId==r.GroupSessionId).Select(g=>g.TherapistUserId).SingleAsync();
                var access=await Eligible(therapist,r.TherapistSessionId,r.GroupSessionId,now);
                bool invalid=access is null || access.Value.Start.UtcDateTime!=r.StartsAt.UtcDateTime ||
                    access.Value.End.UtcDateTime!=r.EndsAt.UtcDateTime;
                if(!invalid)
                {
                    var users=await db.MediaParticipants.Where(p=>p.MediaRoomId==r.MediaRoomId).Select(p=>p.UserId).ToListAsync();
                    foreach(var user in users)
                        if(await Eligible(user,r.TherapistSessionId,r.GroupSessionId,now) is null) {invalid=true;break;}
                }
                if(!startup && !invalid && r.State=="Live") continue;
                var row=await db.MediaRooms.SingleAsync(x=>x.MediaRoomId==r.MediaRoomId);
                if(access is not null && r.EndsAt.UtcDateTime>now)
                    db.AuditLogs.Add(new AuditLog {ActionCode="media.room.rotated",EntityType="MediaRoom",
                        EntityId=r.MediaRoomId.ToString(),Reason="Authorization reconciliation",OccurredAt=now});
                row.State=row.StartedAt!=null && row.EndsAt.UtcDateTime<=now ? "Ended" : "Cancelled";
                row.EndedAt=now;row.IsCurrent=false;
                await db.SaveChangesAsync();
            }
            rooms=await db.MediaRooms.AsNoTracking().ToListAsync();
            var providerRooms=await Provider.ListRooms(new ListRoomsRequest());
            var present=providerRooms.Rooms.Select(x=>x.Name).ToHashSet(StringComparer.Ordinal);
            foreach(var r in rooms)
            {
                bool retire=startup || !r.IsCurrent || r.State is "Waiting" or "Ended" or "Cancelled" || r.EndsAt.UtcDateTime<=now;
                bool sessionEligible=false;
                if(r.IsCurrent && r.State is "Waiting" or "Live" && r.EndsAt.UtcDateTime>now)
                {
                    var therapist=r.TherapistSessionId is int sid ?
                        await db.TherapistSessions.Where(s=>s.TherapistSessionId==sid).Select(s=>s.ConsultationRequest.TherapistUserId).SingleAsync() :
                        await db.GroupSessions.Where(g=>g.GroupSessionId==r.GroupSessionId).Select(g=>g.TherapistUserId).SingleAsync();
                    var eligibility=await Eligible(therapist,r.TherapistSessionId,r.GroupSessionId,now);
                    sessionEligible=eligibility is not null;
                    retire=retire || eligibility is null || (r.State=="Live" && !present.Contains(r.RoomKey)) ||
                        (eligibility is not null && (eligibility.Value.Start.UtcDateTime!=r.StartsAt.UtcDateTime ||
                        eligibility.Value.End.UtcDateTime!=r.EndsAt.UtcDateTime));
                    if(!retire)
                    {
                        var users=await db.MediaParticipants.Where(p=>p.MediaRoomId==r.MediaRoomId)
                            .Select(p=>p.UserId).ToListAsync();
                        foreach(var user in users)
                            if(await Eligible(user,r.TherapistSessionId,r.GroupSessionId,now) is null)
                            { retire=true; break; }
                    }
                }
                if(!retire) continue;
                var row=await db.MediaRooms.SingleAsync(x=>x.MediaRoomId==r.MediaRoomId);
                if(row.State is "Waiting" or "Live")
                {
                    // Only a technical rotation permits a fresh key for this
                    // session. Explicit closure and expired sessions never do.
                    bool rotate=row.IsCurrent && sessionEligible && row.EndsAt.UtcDateTime>now;
                    if(rotate)
                        db.AuditLogs.Add(new AuditLog { ActionCode="media.room.rotated",
                            EntityType="MediaRoom",EntityId=row.MediaRoomId.ToString(),
                            Reason="Authorization reconciliation",OccurredAt=now });
                    // A waiting room expiring unstarted is Cancelled with a real end time.
                    row.State=row.StartedAt!=null && row.EndsAt.UtcDateTime<=now ? "Ended" : "Cancelled";
                    row.EndedAt=now;
                }
                row.IsCurrent=false; await db.SaveChangesAsync();
                if(present.Contains(r.RoomKey)) await CloseProvider(r);
            }
            // Do not delete rooms belonging to another application. An
            // unexpected room on this dedicated local server blocks access.
            var known=rooms.Select(x=>x.RoomKey).ToHashSet(StringComparer.Ordinal);
            if(present.Any(x=>!known.Contains(x))) throw new InvalidOperationException("Unknown provider room");
            gate.Ready=true;
        }
        catch(Exception ex) { gate.Ready=false; log.LogWarning("Media reconciliation blocked: {ErrorType}",ex.GetType().Name); }
        finally { gate.Mutex.Release(); }
    }
    public async Task<bool> End(int actor,int? session,int? group)
    {
        if(!Enabled || !gate.Ready) return false;
        await gate.Mutex.WaitAsync();
        try
        {
            var now=await Now();
            var r=await Current(session,group);
            if(r is null || r.State!="Live") return false;
            // Ownership and active approval are checked even at the end time.
            int owner= r.TherapistSessionId is int sid ?
                await db.TherapistSessions.Where(s=>s.TherapistSessionId==sid).Select(s=>s.ConsultationRequest.TherapistUserId).SingleAsync() :
                await db.GroupSessions.Where(g=>g.GroupSessionId==group).Select(g=>g.TherapistUserId).SingleAsync();
            if(actor!=owner || await TherapistPricingOperations.ApprovedApplicationAsync(db,actor) is null) return false;
            // Ending a technical room does not complete the clinical session.
            r.State="Ended";r.EndedAt=now;r.IsCurrent=false;
            await db.SaveChangesAsync();
            try { await CloseProvider(r); } catch {gate.Ready=false; return false;}
            return true;
        }
        finally {gate.Mutex.Release();}
    }
    public async Task<bool> Remove(int actor,int? session,int? group,long participantId)
    {
        if(!Enabled || !gate.Ready || (session is null)==(group is null)) return false;
        await gate.Mutex.WaitAsync();
        try
        {
            if(!gate.Ready) return false;
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var now=await Now();
            var a=await Eligible(actor,session,group,now);
            var room=await Current(session,group);
            if(a is null || !a.Value.IsTherapist || room?.State!="Live") return false;
            var p=await db.MediaParticipants.SingleOrDefaultAsync(x=>x.MediaParticipantId==participantId && x.MediaRoomId==room.MediaRoomId);
            if(p is null || p.UserId==actor) return false;
            string entity=group!=null ? "MediaGroup" : "MediaIndividual", id=(group??session)!.Value.ToString();
            if(await db.AuditLogs.AnyAsync(a=>a.ActionCode=="media.access.removed" &&
                a.EntityType==entity && a.EntityId==id && a.Reason==p.UserId.ToString())) return false;
            var op=Guid.NewGuid();
            db.AuditLogs.Add(new AuditLog {ActorUserId=actor,ActionCode="media.access.removed",EntityType=entity,
                EntityId=id,Reason=p.UserId.ToString(),OccurredAt=now});
            db.MediaModerationEvents.Add(new MediaModerationEvent {MediaRoomId=room.MediaRoomId,ActorUserId=actor,
                TargetParticipantId=p.MediaParticipantId,Action="Remove",Outcome="Requested",OperationKey=op});
            // Self-hosted LiveKit cannot durably revoke an issued token for a
            // still-open room. Retire this key for everyone before removing
            // the provider room; only a fresh key can serve remaining users.
            db.AuditLogs.Add(new AuditLog {ActionCode="media.room.rotated",EntityType="MediaRoom",
                EntityId=room.MediaRoomId.ToString(),Reason="Participant removal",OccurredAt=now});
            room.State="Cancelled";room.EndedAt=now;room.IsCurrent=false;
            await db.SaveChangesAsync();await tx.CommitAsync();
            bool success=false;
            try
            {
                await CloseProvider(room);
                success=true;
            }
            catch { gate.Ready=false; }
            db.MediaModerationEvents.Add(new MediaModerationEvent {MediaRoomId=room.MediaRoomId,ActorUserId=actor,
                TargetParticipantId=p.MediaParticipantId,Action="Remove",Outcome=success?"Succeeded":"Failed",OperationKey=op});
            await db.SaveChangesAsync();
            if(!success) gate.Ready=false;
            return success;
        }
        finally {gate.Mutex.Release();}
    }
}
