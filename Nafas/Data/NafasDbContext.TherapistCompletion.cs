using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public DbSet<CareRelationshipAgreement> CareRelationshipAgreementHistory => Set<CareRelationshipAgreement>();
    public DbSet<ClinicalNoteRevision> ClinicalNoteRevisions => Set<ClinicalNoteRevision>();
    public DbSet<GroupParticipationStatusHistory> GroupParticipationStatusHistory => Set<GroupParticipationStatusHistory>();

    private static void ConfigureTherapistCompletion(ModelBuilder b)
    {
        var a = b.Entity<CareRelationshipAgreement>();
        a.ToTable("CareRelationshipAgreementHistory", t => {
            t.HasTrigger("TR_CareAgreement_Protect"); t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_CareAgreement_Actor", "ActorUserID IN(PersonalUserID,TherapistUserID) AND PersonalUserID<>TherapistUserID");
            t.HasCheckConstraint("CK_CareAgreement_Decision", "Decision IN(N'Agreed',N'Rejected',N'Withdrawn')");
            t.HasCheckConstraint("CK_CareAgreement_Reason", "Decision=N'Agreed' OR (Reason IS NOT NULL AND LEN(LTRIM(RTRIM(Reason)))>0)");
        });
        a.HasKey(x => x.AgreementEventId);
        a.Property(x => x.Decision).HasMaxLength(20);
        a.Property(x => x.Reason).HasMaxLength(1000);
        a.Property(x => x.ChangedAt).HasDefaultValueSql("sysutcdatetime()");
        a.HasOne<ConsultationRequest>().WithMany().HasForeignKey(x => x.SourceConsultationRequestId).OnDelete(DeleteBehavior.NoAction);
        a.HasOne<User>().WithMany().HasForeignKey(x => x.PersonalUserId).OnDelete(DeleteBehavior.NoAction);
        a.HasOne<User>().WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.NoAction);
        a.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.NoAction);
        a.HasIndex(x => new { x.SourceConsultationRequestId, x.ActorUserId, x.AgreementEventId }).HasDatabaseName("IX_CareAgreement_Latest");
        var n = b.Entity<ClinicalNoteRevision>();
        n.ToTable("ClinicalNoteRevisions", t => {
            t.HasTrigger("TR_ClinicalRevision_Protect"); t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_ClinicalRevision_Number", "RevisionNumber>0");
            t.HasCheckConstraint("CK_ClinicalRevision_Text", "LEN(LTRIM(RTRIM(NoteText)))>0 AND LEN(LTRIM(RTRIM(Reason)))>0");
        });
        n.HasKey(x => x.RevisionId);
        n.Property(x => x.NoteText).HasColumnType("nvarchar(max)");
        n.Property(x => x.Reason).HasMaxLength(1000);
        n.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
        n.HasOne<ClinicalNote>().WithMany().HasForeignKey(x => x.ClinicalNoteId).OnDelete(DeleteBehavior.NoAction);
        n.HasOne<User>().WithMany().HasForeignKey(x => x.AuthorTherapistUserId).OnDelete(DeleteBehavior.NoAction);
        n.HasIndex(x => new { x.ClinicalNoteId, x.RevisionNumber }).IsUnique();
        var g = b.Entity<GroupParticipationStatusHistory>();
        g.ToTable("GroupParticipationStatusHistory", t => {
            t.HasTrigger("TR_GroupHistory_Protect"); t.UseSqlOutputClause(false);
            t.HasCheckConstraint("CK_GroupHistory_Status", "NewStatus IN(N'Requested',N'Waitlisted',N'Reserved',N'Cancelled',N'Expired',N'Rejected') AND (PreviousStatus IS NULL OR PreviousStatus IN(N'Requested',N'Waitlisted',N'Reserved'))");
            t.HasCheckConstraint("CK_GroupHistory_Actor", "(ActorUserID IS NOT NULL AND OperationCode=N'User') OR (ActorUserID IS NULL AND OperationCode IN(N'ExpirationReconciliation',N'WaitlistPromotion'))");
            t.HasCheckConstraint("CK_GroupHistory_Transition", "(PreviousStatus IS NULL AND NewStatus=N'Requested') OR (PreviousStatus=N'Requested' AND NewStatus IN(N'Waitlisted',N'Reserved',N'Cancelled',N'Rejected')) OR (PreviousStatus=N'Waitlisted' AND NewStatus IN(N'Reserved',N'Cancelled')) OR (PreviousStatus=N'Reserved' AND NewStatus IN(N'Expired',N'Cancelled'))");
        });
        g.HasKey(x => x.StatusHistoryId);
        g.Property(x => x.PreviousStatus).HasMaxLength(20);
        g.Property(x => x.NewStatus).HasMaxLength(20);
        g.Property(x => x.OperationCode).HasMaxLength(40);
        g.Property(x => x.Reason).HasMaxLength(1000);
        g.Property(x => x.ChangedAt).HasDefaultValueSql("sysutcdatetime()");
        g.HasOne<GroupSessionParticipation>().WithMany().HasForeignKey(x => x.ParticipationId).OnDelete(DeleteBehavior.NoAction);
        g.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.NoAction);
        g.HasIndex(x => new { x.ParticipationId, x.StatusHistoryId }).HasDatabaseName("IX_GroupHistory_Participation");
        g.HasIndex(x => new { x.ParticipationId, x.NewStatus }).IsUnique().HasDatabaseName("UX_GroupHistory_Transition");
        foreach (var entity in new[] { a.Metadata, n.Metadata, g.Metadata })
            foreach (var property in entity.GetProperties().Where(p => p.Name.EndsWith("Id", StringComparison.Ordinal)))
                property.SetColumnName(property.Name[..^2] + "ID");
        b.Entity<Notification>().ToTable("Notifications", t => { t.HasTrigger("TR_GroupNotification_Validate"); t.UseSqlOutputClause(false); });
        b.Entity<Notification>().Property(x => x.GroupSessionId).HasColumnName("GroupSessionID");
        b.Entity<Notification>().Property(x => x.ParticipationId).HasColumnName("ParticipationID");
        b.Entity<TherapistAssignment>().ToTable("TherapistAssignments", t => { t.HasTrigger("TR_TherapistAssignments_Validate"); t.UseSqlOutputClause(false); });
        b.Entity<Notification>().HasOne<GroupSession>().WithMany().HasForeignKey(x => x.GroupSessionId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Notification>().HasOne<GroupSessionParticipation>().WithMany().HasForeignKey(x => x.ParticipationId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Notification>().HasIndex(x => x.GroupSessionId).HasFilter("[GroupSessionID] IS NOT NULL").HasDatabaseName("IX_Notifications_GroupSession");
        b.Entity<Notification>().HasIndex(x => x.ParticipationId).HasFilter("[ParticipationID] IS NOT NULL").HasDatabaseName("IX_Notifications_Participation");
        b.Entity<Notification>().HasIndex(x => new { x.RecipientUserId, x.GroupSessionId, x.ParticipationId, x.ResourceKey })
            .IsUnique().HasFilter("[GroupSessionID] IS NOT NULL").HasDatabaseName("UX_Notifications_GroupEvent");
    }
}
