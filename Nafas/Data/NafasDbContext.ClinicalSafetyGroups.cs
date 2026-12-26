using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public DbSet<ClinicalNote> ClinicalNotes => Set<ClinicalNote>();
    public DbSet<SafetyAlert> SafetyAlerts => Set<SafetyAlert>();
    public DbSet<SafetyAlertReview> SafetyAlertReviews => Set<SafetyAlertReview>();
    public DbSet<TherapistFollowUp> TherapistFollowUps => Set<TherapistFollowUp>();
    public DbSet<GroupSession> GroupSessions => Set<GroupSession>();
    public DbSet<GroupSessionReview> GroupSessionReviews => Set<GroupSessionReview>();
    public DbSet<GroupSessionParticipation> GroupSessionParticipations => Set<GroupSessionParticipation>();

    private static void ConfigureClinicalSafetyGroups(ModelBuilder b)
    {
        // Match the SQL Server column names and trigger-aware inserts in the update script.
        void Table<T>(string name, string trigger) where T : class
        {
            var e = b.Entity<T>();
            e.ToTable(name, t => { t.HasTrigger(trigger); t.UseSqlOutputClause(false); });
            foreach (var p in e.Metadata.GetProperties())
                if (p.Name.EndsWith("Id", StringComparison.Ordinal))
                    e.Property(p.Name).HasColumnName(p.Name[..^2] + "ID");
        }
        Table<ClinicalNote>("ClinicalNotes", "TR_ClinicalNotes_Protect");
        var n = b.Entity<ClinicalNote>();
        n.ToTable(t => {
            t.HasCheckConstraint("CK_ClinicalNotes_Status", "Status IN (N'Draft',N'Finalized')");
            t.HasCheckConstraint("CK_ClinicalNotes_Text", "LEN(LTRIM(RTRIM(NoteText))) > 0");
            t.HasCheckConstraint("CK_ClinicalNotes_Participants", "TherapistUserID <> PersonalUserID");
        });
        n.HasKey(x => x.ClinicalNoteId);
        n.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Draft");
        n.Property(x => x.NoteText).HasColumnType("nvarchar(max)");
        n.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
        n.Property(x => x.UpdatedAt).HasDefaultValueSql("sysutcdatetime()");
        n.HasOne<User>().WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.NoAction);
        n.HasOne<User>().WithMany().HasForeignKey(x => x.PersonalUserId).OnDelete(DeleteBehavior.NoAction);
        n.HasOne<TherapistSession>().WithMany().HasForeignKey(x => x.TherapistSessionId).OnDelete(DeleteBehavior.NoAction);
        n.HasIndex(x => new { x.TherapistUserId, x.PersonalUserId, x.CreatedAt }).HasDatabaseName("IX_ClinicalNotes_TherapistPersonal");
        Table<SafetyAlert>("SafetyAlerts", "TR_SafetyAlerts_Protect");
        var a = b.Entity<SafetyAlert>();
        a.ToTable(t => {
            t.HasCheckConstraint("CK_SafetyAlerts_Status", "(Status IN (N'Open',N'InReview') AND ClosedAt IS NULL) OR (Status=N'Closed' AND ClosedAt IS NOT NULL AND ClosedAt>=CreatedAt)");
            t.HasCheckConstraint("CK_SafetyAlerts_Severity", "Severity IN (N'Low',N'Medium',N'High',N'Critical')");
        });
        a.HasKey(x => x.SafetyAlertId);
        a.HasIndex(x => new { x.PersonalUserId, x.SourceEventId }).IsUnique().HasFilter("[SourceEventID] IS NOT NULL").HasDatabaseName("UX_SafetyAlerts_User_SourceEvent");
        a.Property(x => x.AlertType).HasMaxLength(40);
        a.Property(x => x.Severity).HasMaxLength(20);
        a.Property(x => x.Source).HasMaxLength(40);
        a.Property(x => x.Summary).HasMaxLength(1000);
        a.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Open");
        a.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
        a.HasOne<User>().WithMany().HasForeignKey(x => x.PersonalUserId).OnDelete(DeleteBehavior.NoAction);
        a.HasIndex(x => new { x.Status, x.CreatedAt }).HasDatabaseName("IX_SafetyAlerts_StatusCreated");
        Table<SafetyAlertReview>("SafetyAlertReviews", "TR_SafetyAlertReviews_Protect");
        var r = b.Entity<SafetyAlertReview>();
        r.ToTable(t => {
            t.HasCheckConstraint("CK_SafetyAlertReviews_Decision", "Decision IN (N'Reviewed',N'Closed')");
            t.HasCheckConstraint("CK_SafetyAlertReviews_Reason", "LEN(LTRIM(RTRIM(ReviewNotes))) > 0");
        });
        r.HasKey(x => x.SafetyAlertReviewId);
        r.HasOne<User>().WithMany().HasForeignKey(x => x.EscalationRecipientUserId).OnDelete(DeleteBehavior.NoAction);
        r.HasOne<FamilyConnectionPermissionHistory>().WithMany().HasForeignKey(x => x.FamilyPermissionEventId).OnDelete(DeleteBehavior.NoAction);
        r.HasOne<TherapistAssignment>().WithMany().HasForeignKey(x => x.TherapistAssignmentId).OnDelete(DeleteBehavior.NoAction);
        r.Property(x => x.Decision).HasMaxLength(20);
        r.Property(x => x.ReviewNotes).HasMaxLength(1000);
        r.Property(x => x.ReviewedAt).HasDefaultValueSql("sysutcdatetime()");
        r.HasOne<SafetyAlert>().WithMany().HasForeignKey(x => x.SafetyAlertId).OnDelete(DeleteBehavior.NoAction);
        r.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        r.HasIndex(x => new { x.SafetyAlertId, x.ReviewedAt }).HasDatabaseName("IX_SafetyAlertReviews_Alert");
        Table<TherapistFollowUp>("TherapistFollowUps", "TR_TherapistFollowUps_Protect");
        var f = b.Entity<TherapistFollowUp>();
        f.ToTable(t => t.HasCheckConstraint("CK_TherapistFollowUps_Status", "(Status=N'Assigned' AND CompletedAt IS NULL) OR (Status=N'Completed' AND CompletedAt IS NOT NULL AND CompletedAt>=CreatedAt)"));
        f.HasKey(x => x.TherapistFollowUpId);
        f.HasOne<SafetyAlertReview>().WithMany().HasForeignKey(x => x.SafetyAlertReviewId).OnDelete(DeleteBehavior.NoAction);
        f.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Assigned");
        f.Property(x => x.Notes).HasMaxLength(1000);
        f.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
        f.HasOne<SafetyAlert>().WithMany().HasForeignKey(x => x.SafetyAlertId).OnDelete(DeleteBehavior.NoAction);
        f.HasOne<User>().WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.NoAction);
        f.HasOne<User>().WithMany().HasForeignKey(x => x.AssignedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        f.HasIndex(x => x.SafetyAlertId).IsUnique().HasDatabaseName("UX_TherapistFollowUps_Alert");
        f.HasIndex(x => new { x.TherapistUserId, x.Status, x.DueAt }).HasDatabaseName("IX_TherapistFollowUps_Therapist");
        Table<GroupSession>("GroupSessions", "TR_GroupSessions_Protect");
        var g = b.Entity<GroupSession>();
        g.ToTable(t => {
            t.HasCheckConstraint("CK_GroupSessions_Status", "PublicationStatus IN (N'Draft',N'Pending',N'Approved',N'Rejected',N'NeedsChanges')");
            t.HasCheckConstraint("CK_GroupSessions_Times", "EndsAt>StartsAt AND DATEDIFF(minute,StartsAt,EndsAt) BETWEEN 15 AND 180");
            t.HasCheckConstraint("CK_GroupSessions_Capacity", "Capacity BETWEEN 2 AND 30");
            t.HasCheckConstraint("CK_GroupSessions_Price", "Price>0 AND Currency='JOD'");
            t.HasCheckConstraint("CK_GroupSessions_Audio", "AudioOnly=1 AND CameraRequired=0");
            t.HasCheckConstraint("CK_GroupSessions_Proposal", "PublicationStatus=N'Draft' OR PriceProposalID IS NOT NULL");
        });
        g.HasKey(x => x.GroupSessionId);
        g.Property(x => x.Title).HasMaxLength(100);
        g.Property(x => x.Description).HasMaxLength(500);
        g.Property(x => x.Topic).HasMaxLength(100);
        g.Property(x => x.StartsAt).HasPrecision(0);
        g.Property(x => x.EndsAt).HasPrecision(0);
        g.Property(x => x.Price).HasPrecision(11, 3);
        g.Property(x => x.Currency).HasColumnType("char(3)").HasDefaultValue("JOD");
        g.Property(x => x.PublicationStatus).HasMaxLength(20).HasDefaultValue("Draft");
        g.Property(x => x.AudioOnly).HasDefaultValue(true);
        g.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
        g.HasOne<User>().WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.NoAction);
        g.HasOne<SupportGroup>().WithMany().HasForeignKey(x => x.SupportGroupId).OnDelete(DeleteBehavior.NoAction);
        g.HasOne<TherapistPriceProposal>().WithMany().HasForeignKey(x => x.PriceProposalId).OnDelete(DeleteBehavior.NoAction);
        g.HasIndex(x => x.PriceProposalId).IsUnique().HasFilter("[PriceProposalID] IS NOT NULL").HasDatabaseName("UX_GroupSessions_Proposal");
        g.HasIndex(x => new { x.TherapistUserId, x.PublicationStatus }).HasDatabaseName("IX_GroupSessions_TherapistStatus");
        g.HasIndex(x => new { x.PublicationStatus, x.StartsAt }).HasDatabaseName("IX_GroupSessions_PublicStart");
        Table<GroupSessionReview>("GroupSessionReviewHistory", "TR_GroupSessionReviewHistory_Protect");
        var v = b.Entity<GroupSessionReview>();
        v.ToTable(t => {
            t.HasCheckConstraint("CK_GroupSessionReview_Decision", "Decision IN (N'SessionApproved',N'PriceApproved',N'Rejected',N'NeedsChanges')");
            t.HasCheckConstraint("CK_GroupSessionReview_Reason", "Decision IN (N'SessionApproved',N'PriceApproved') OR (ReviewReason IS NOT NULL AND LEN(LTRIM(RTRIM(ReviewReason)))>0)");
        });
        v.HasKey(x => x.ReviewId);
        v.Property(x => x.Decision).HasMaxLength(20);
        v.Property(x => x.ReviewReason).HasMaxLength(1000);
        v.Property(x => x.ReviewedAt).HasDefaultValueSql("sysutcdatetime()");
        v.HasOne<GroupSession>().WithMany().HasForeignKey(x => x.GroupSessionId).OnDelete(DeleteBehavior.NoAction);
        v.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        v.HasIndex(x => new { x.GroupSessionId, x.Decision }).IsUnique().HasDatabaseName("UX_GroupSessionReview_Decision");
        Table<GroupSessionParticipation>("GroupSessionParticipation", "TR_GroupSessionParticipation_Protect");
        var p = b.Entity<GroupSessionParticipation>();
        p.ToTable(t => {
            t.HasCheckConstraint("CK_GroupParticipation_Status", "Status IN (N'Requested',N'Waitlisted',N'Reserved',N'Cancelled',N'Expired',N'Rejected')");
            t.HasCheckConstraint("CK_GroupParticipation_Nickname", "LEN(LTRIM(RTRIM(Nickname)))>0");
            t.HasCheckConstraint("CK_GroupParticipation_Review", "(ReviewedByTherapistUserID IS NULL AND ReviewedAt IS NULL) OR (ReviewedByTherapistUserID IS NOT NULL AND ReviewedAt IS NOT NULL)");
            t.HasCheckConstraint("CK_GroupParticipation_Reservation", "(Status=N'Reserved' AND PaymentDeadline IS NOT NULL AND ReviewedAt IS NOT NULL) OR Status<>N'Reserved'");
            t.HasCheckConstraint("CK_GroupParticipation_Waitlist", "WaitlistPosition IS NULL OR WaitlistPosition>0");
        });
        p.HasKey(x => x.ParticipationId);
        p.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Requested");
        p.Property(x => x.Nickname).HasMaxLength(24);
        p.Property(x => x.RequestedAt).HasDefaultValueSql("sysutcdatetime()");
        p.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
        p.HasOne<GroupSession>().WithMany().HasForeignKey(x => x.GroupSessionId).OnDelete(DeleteBehavior.NoAction);
        p.HasOne<User>().WithMany().HasForeignKey(x => x.PersonalUserId).OnDelete(DeleteBehavior.NoAction);
        p.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedByTherapistUserId).OnDelete(DeleteBehavior.NoAction);
        p.HasIndex(x => new { x.GroupSessionId, x.PersonalUserId }).IsUnique().HasFilter("[Status] IN (N'Requested',N'Waitlisted',N'Reserved')").HasDatabaseName("UX_GroupParticipation_Active");
        p.HasIndex(x => new { x.GroupSessionId, x.Status, x.RequestedAt, x.ParticipationId }).HasDatabaseName("IX_GroupParticipation_Queue");
        p.HasIndex(x => new { x.PersonalUserId, x.GroupSessionId }).HasDatabaseName("IX_GroupParticipation_Personal");
    }
}

