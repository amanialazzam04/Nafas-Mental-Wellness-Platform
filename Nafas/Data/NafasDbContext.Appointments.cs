using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public virtual DbSet<TherapistAvailabilityWindow> TherapistAvailabilityWindows { get; set; }
    public virtual DbSet<AppointmentProposal> AppointmentProposals { get; set; }
    public virtual DbSet<AppointmentDecisionHistory> AppointmentDecisionHistories { get; set; }

    private static void ConfigureAppointments(ModelBuilder b)
    {
        b.Entity<TherapistAvailabilityWindow>(e =>
        {
            e.ToTable("TherapistAvailabilityWindows", t => t.HasCheckConstraint("CK_Availability_Interval", "[EndsAt]>[StartsAt]"));
            e.HasKey(x => x.AvailabilityWindowId).HasName("PK_TherapistAvailabilityWindows");
            e.Property(x => x.AvailabilityWindowId).HasColumnName("AvailabilityWindowID");
            e.Property(x => x.TherapistUserId).HasColumnName("TherapistUserID");
            e.Property(x => x.StartsAt).HasPrecision(0);
            e.Property(x => x.EndsAt).HasPrecision(0);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)").HasDefaultValueSql("(sysutcdatetime())");
            e.HasIndex(x => new { x.TherapistUserId, x.StartsAt }).HasDatabaseName("IX_TherapistAvailabilityWindows_Therapist_Start");
            e.HasOne(x => x.TherapistUser).WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Availability_Therapist");
        });
        b.Entity<AppointmentProposal>(e =>
        {
            e.ToTable("AppointmentProposals", t => {
                t.HasTrigger("TR_AppointmentProposals_Protect"); t.UseSqlOutputClause(false);
                t.HasCheckConstraint("CK_AppointmentProposals_Interval", "[EndsAt]>[StartsAt]");
            });
            e.HasKey(x => x.ProposalId).HasName("PK_AppointmentProposals");
            e.Property(x => x.ProposalId).HasColumnName("ProposalID");
            e.Property(x => x.ConsultationRequestId).HasColumnName("ConsultationRequestID");
            e.Property(x => x.TherapistUserId).HasColumnName("TherapistUserID");
            e.Property(x => x.StartsAt).HasPrecision(0);
            e.Property(x => x.EndsAt).HasPrecision(0);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(7)").HasDefaultValueSql("(sysutcdatetime())");
            e.HasIndex(x => new { x.ConsultationRequestId, x.ProposalId }).HasDatabaseName("IX_AppointmentProposals_Request");
            e.HasOne(x => x.ConsultationRequest).WithMany().HasForeignKey(x => x.ConsultationRequestId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AppointmentProposals_Request");
            e.HasOne(x => x.TherapistUser).WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AppointmentProposals_Therapist");
        });
        b.Entity<AppointmentDecisionHistory>(e =>
        {
            e.ToTable("AppointmentDecisionHistory", t => {
                t.HasTrigger("TR_AppointmentDecisionHistory_Protect"); t.UseSqlOutputClause(false);
                t.HasCheckConstraint("CK_AppointmentDecisionHistory_Decision", "[Decision] IN (N'Approved',N'Rejected',N'Withdrawn')");
            });
            e.HasKey(x => x.DecisionId).HasName("PK_AppointmentDecisionHistory");
            e.Property(x => x.DecisionId).HasColumnName("DecisionID");
            e.Property(x => x.ProposalId).HasColumnName("ProposalID");
            e.Property(x => x.ActorUserId).HasColumnName("ActorUserID");
            e.Property(x => x.Decision).HasMaxLength(20);
            e.Property(x => x.ChangedAt).HasColumnType("datetime2(7)").HasDefaultValueSql("(sysutcdatetime())");
            e.HasIndex(x => new { x.ProposalId, x.ActorUserId, x.DecisionId }).IsDescending(false, false, true).HasDatabaseName("IX_AppointmentDecisionHistory_Latest");
            e.HasOne(x => x.Proposal).WithMany(x => x.Decisions).HasForeignKey(x => x.ProposalId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AppointmentDecisions_Proposal");
            e.HasOne(x => x.ActorUser).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AppointmentDecisions_Actor");
        });
        b.Entity<TherapistSession>(e =>
        {
            e.ToTable("TherapistSessions", t => { t.HasTrigger("TR_TherapistSessions_Validate"); t.UseSqlOutputClause(false); });
            e.Property(x => x.AppointmentProposalId).HasColumnName("AppointmentProposalID");
            e.HasIndex(x => x.AppointmentProposalId).IsUnique().HasFilter("[AppointmentProposalID] IS NOT NULL").HasDatabaseName("UX_TherapistSessions_AppointmentProposal");
            e.HasOne(x => x.AppointmentProposal).WithOne(x => x.Session).HasForeignKey<TherapistSession>(x => x.AppointmentProposalId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_TherapistSessions_AppointmentProposal");
        });
    }
}
