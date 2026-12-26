using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public DbSet<MediaRoom> MediaRooms => Set<MediaRoom>();
    public DbSet<MediaParticipant> MediaParticipants => Set<MediaParticipant>();
    public DbSet<MediaAttendanceInterval> MediaAttendanceIntervals => Set<MediaAttendanceInterval>();
    public DbSet<MediaWebhookEvent> MediaWebhookEvents => Set<MediaWebhookEvent>();
    public DbSet<MediaModerationEvent> MediaModerationEvents => Set<MediaModerationEvent>();

    private static void ConfigureMedia(ModelBuilder b)
    {
        b.Entity<MediaRoom>(e=>{
            e.ToTable("MediaRooms",t=>{
                t.HasCheckConstraint("CK_MediaRooms_SessionReference","(TherapistSessionID IS NOT NULL AND GroupSessionID IS NULL) OR (TherapistSessionID IS NULL AND GroupSessionID IS NOT NULL)");
                t.HasCheckConstraint("CK_MediaRooms_State","State IN ('Waiting','Live','Ended','Cancelled')");
                t.HasCheckConstraint("CK_MediaRooms_ScheduledTimes","OpensAt<=StartsAt AND StartsAt<EndsAt");
                t.HasCheckConstraint("CK_MediaRooms_StateTimes","(State='Waiting' AND StartedAt IS NULL AND EndedAt IS NULL) OR (State='Live' AND StartedAt IS NOT NULL AND EndedAt IS NULL) OR (State='Ended' AND StartedAt IS NOT NULL AND EndedAt IS NOT NULL AND EndedAt>=StartedAt) OR (State='Cancelled' AND EndedAt IS NOT NULL AND (StartedAt IS NULL OR EndedAt>=StartedAt))");
            });
            e.HasKey(x=>x.MediaRoomId);
            e.Property(x=>x.MediaRoomId).HasColumnName("MediaRoomId");
            e.Property(x=>x.TherapistSessionId).HasColumnName("TherapistSessionID");
            e.Property(x=>x.GroupSessionId).HasColumnName("GroupSessionID");
            e.Property(x=>x.RoomKey).HasMaxLength(64).IsUnicode(false).UseCollation("Latin1_General_100_BIN2");
            e.Property(x=>x.State).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Waiting");
            e.Property(x=>x.OpensAt).HasColumnType("datetimeoffset(0)");
            e.Property(x=>x.StartsAt).HasColumnType("datetimeoffset(0)");
            e.Property(x=>x.EndsAt).HasColumnType("datetimeoffset(0)");
            e.Property(x=>x.StartedAt).HasColumnType("datetime2(3)");
            e.Property(x=>x.EndedAt).HasColumnType("datetime2(3)");
            e.Property(x=>x.CreatedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("sysutcdatetime()");
            e.Property(x=>x.IsCurrent).HasDefaultValue(true);
            e.Property(x=>x.RowVersion).IsRowVersion();
            e.HasIndex(x=>x.RoomKey).IsUnique().HasDatabaseName("UX_MediaRooms_RoomKey");
            e.HasIndex(x=>x.TherapistSessionId).IsUnique().HasFilter("[TherapistSessionID] IS NOT NULL AND [IsCurrent]=1").HasDatabaseName("UX_MediaRooms_CurrentTherapistSession");
            e.HasIndex(x=>x.GroupSessionId).IsUnique().HasFilter("[GroupSessionID] IS NOT NULL AND [IsCurrent]=1").HasDatabaseName("UX_MediaRooms_CurrentGroupSession");
            e.HasOne<TherapistSession>().WithMany().HasForeignKey(x=>x.TherapistSessionId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaRooms_TherapistSessions");
            e.HasOne<GroupSession>().WithMany().HasForeignKey(x=>x.GroupSessionId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaRooms_GroupSessions");
        });
        b.Entity<MediaParticipant>(e=>{
            e.ToTable("MediaParticipants"); e.HasKey(x=>x.MediaParticipantId);
            e.Property(x=>x.MediaParticipantId).HasColumnName("MediaParticipantId");
            e.Property(x=>x.MediaRoomId).HasColumnName("MediaRoomId");
            e.Property(x=>x.UserId).HasColumnName("UserID");
            e.Property(x=>x.ParticipantKey).HasMaxLength(64).IsUnicode(false).UseCollation("Latin1_General_100_BIN2");
            e.Property(x=>x.DisplayAlias).HasMaxLength(80);
            e.Property(x=>x.CreatedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("sysutcdatetime()");
            e.HasIndex(x=>x.ParticipantKey).IsUnique().HasDatabaseName("UX_MediaParticipants_Key");
            e.HasIndex(x=>new{x.MediaRoomId,x.UserId}).IsUnique().HasDatabaseName("UX_MediaParticipants_Room_User");
            e.HasAlternateKey(x=>new{x.MediaRoomId,x.MediaParticipantId});
            // The SQL schema uses a unique index for this composite key.
            e.HasOne<MediaRoom>().WithMany().HasForeignKey(x=>x.MediaRoomId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaParticipants_Room");
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaParticipants_User");
        });
        b.Entity<MediaAttendanceInterval>(e=>{
            e.ToTable("MediaAttendanceIntervals",t=>{
                t.HasCheckConstraint("CK_MediaAttendanceIntervals_Time","LeftAt IS NULL OR LeftAt>=JoinedAt");
                t.HasCheckConstraint("CK_MediaAttendanceIntervals_LeaveReason","LeaveReason IS NULL OR LeaveReason IN ('Left','Disconnected','RoomClosed','Reconciled')");
            }); e.HasKey(x=>x.AttendanceIntervalId);
            e.Property(x=>x.MediaParticipantId).HasColumnName("MediaParticipantId");
            e.Property(x=>x.AttendanceIntervalId).HasColumnName("AttendanceIntervalId");
            e.Property(x=>x.MediaParticipantId).HasColumnName("MediaParticipantId");
            e.Property(x=>x.ProviderParticipantSid).HasMaxLength(64).IsUnicode(false);
            e.Property(x=>x.LeaveReason).HasMaxLength(32).IsUnicode(false);
            e.Property(x=>x.JoinedAt).HasColumnType("datetime2(3)");
            e.Property(x=>x.LeftAt).HasColumnType("datetime2(3)");
            e.Property(x=>x.CreatedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("sysutcdatetime()");
            e.HasIndex(x=>new{x.MediaParticipantId,x.ProviderParticipantSid,x.JoinedAt}).IsUnique().HasDatabaseName("UX_MediaAttendanceIntervals_Event");
            e.HasIndex(x=>x.MediaParticipantId).IsUnique().HasFilter("[LeftAt] IS NULL").HasDatabaseName("UX_MediaAttendanceIntervals_Open");
            e.HasOne<MediaParticipant>().WithMany().HasForeignKey(x=>x.MediaParticipantId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaAttendanceIntervals_Participant");
        });
        b.Entity<MediaWebhookEvent>(e=>{
            e.ToTable("MediaWebhookEvents",t=>{
                t.HasCheckConstraint("CK_MediaWebhookEvents_Status","ProcessingStatus IN ('Received','Processed','Deferred','Failed')");
                t.HasCheckConstraint("CK_MediaWebhookEvents_RoomRequired","MediaParticipantId IS NULL OR MediaRoomId IS NOT NULL");
            }); e.HasKey(x=>x.MediaWebhookEventId);
            e.Property(x=>x.MediaWebhookEventId).HasColumnName("MediaWebhookEventId");
            e.Property(x=>x.MediaRoomId).HasColumnName("MediaRoomId");
            e.Property(x=>x.MediaParticipantId).HasColumnName("MediaParticipantId");
            e.Property(x=>x.ProviderEventId).HasMaxLength(100).IsUnicode(false);
            e.Property(x=>x.ProviderEventId).HasColumnName("ProviderEventId");
            e.Property(x=>x.EventType).HasMaxLength(50).IsUnicode(false);
            e.Property(x=>x.OccurredAt).HasColumnType("datetime2(3)");
            e.Property(x=>x.ReceivedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("sysutcdatetime()");
            e.Property(x=>x.ProcessedAt).HasColumnType("datetime2(3)");
            e.Property(x=>x.ProcessingStatus).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Received");
            e.Property(x=>x.ProviderParticipantSid).HasMaxLength(64).IsUnicode(false);
            e.HasIndex(x=>x.ProviderEventId).IsUnique().HasDatabaseName("UX_MediaWebhookEvents_ProviderEventId");
            e.HasOne<MediaRoom>().WithMany().HasForeignKey(x=>x.MediaRoomId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaWebhookEvents_Room");
            e.HasOne<MediaParticipant>().WithMany().HasForeignKey(x=>new{x.MediaRoomId,x.MediaParticipantId}).HasPrincipalKey(x=>new{x.MediaRoomId,x.MediaParticipantId}).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaWebhookEvents_RoomParticipant");
        });
        b.Entity<MediaModerationEvent>(e=>{
            e.ToTable("MediaModerationEvents",t=>{
                t.HasTrigger("TR_MediaModerationEvents_Protect");t.UseSqlOutputClause(false);
                t.HasCheckConstraint("CK_MediaModerationEvents_Action","Action IN ('RaiseHand','LowerHand','Mute','Remove')");
                t.HasCheckConstraint("CK_MediaModerationEvents_Outcome","Outcome IN ('Requested','Succeeded','Failed')");
            });e.HasKey(x=>x.MediaModerationEventId);
            e.Property(x=>x.MediaModerationEventId).HasColumnName("MediaModerationEventId");
            e.Property(x=>x.MediaRoomId).HasColumnName("MediaRoomId");
            e.Property(x=>x.TargetParticipantId).HasColumnName("TargetParticipantId");
            e.Property(x=>x.ActorUserId).HasColumnName("ActorUserID");
            e.Property(x=>x.Action).HasMaxLength(20).IsUnicode(false);
            e.Property(x=>x.Outcome).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Requested");
            e.Property(x=>x.OccurredAt).HasColumnType("datetime2(3)").HasDefaultValueSql("sysutcdatetime()");
            e.HasOne<MediaRoom>().WithMany().HasForeignKey(x=>x.MediaRoomId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaModerationEvents_Room");
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ActorUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaModerationEvents_Actor");
            e.HasOne<MediaParticipant>().WithMany().HasForeignKey(x=>new{x.MediaRoomId,x.TargetParticipantId}).HasPrincipalKey(x=>new{x.MediaRoomId,x.MediaParticipantId}).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_MediaModerationEvents_RoomParticipant");
        });
    }
}
