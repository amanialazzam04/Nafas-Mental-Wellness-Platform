using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public DbSet<TherapistAssignment> TherapistAssignments { get; set; } = null!;

    private static void ConfigureConsultations(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TherapistAssignment>(e =>
        {
            e.ToTable("TherapistAssignments", t => {
                t.HasTrigger("TR_TherapistAssignments_Validate");
                t.UseSqlOutputClause(false);
                t.HasCheckConstraint("CK_TherapistAssignments_Participants", "[PersonalUserID] <> [TherapistUserID]");
                t.HasCheckConstraint("CK_TherapistAssignments_Status", "([Status]=N'Active' AND [EndedAt] IS NULL) OR ([Status]=N'Ended' AND [EndedAt] IS NOT NULL AND [EndedAt]>=[AssignedAt])");
            });
            e.HasKey(x => x.AssignmentId).HasName("PK_TherapistAssignments");
            e.Property(x => x.AssignmentId).HasColumnName("AssignmentID");
            e.Property(x => x.PersonalUserId).HasColumnName("PersonalUserID");
            e.Property(x => x.TherapistUserId).HasColumnName("TherapistUserID");
            e.Property(x => x.SourceConsultationRequestId).HasColumnName("SourceConsultationRequestID");
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.AssignedAt).HasPrecision(7).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.EndedAt).HasPrecision(7);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.PersonalUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_TherapistAssignments_Personal");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_TherapistAssignments_Therapist");
            e.HasOne<ConsultationRequest>().WithMany().HasForeignKey(x => x.SourceConsultationRequestId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_TherapistAssignments_Request");
            e.HasIndex(x => x.PersonalUserId).IsUnique().HasFilter("[Status]=N'Active'").HasDatabaseName("UX_TherapistAssignments_ActivePersonal");
            e.HasIndex(x => new { x.TherapistUserId, x.Status }).HasDatabaseName("IX_TherapistAssignments_TherapistStatus");
            e.HasIndex(x => x.SourceConsultationRequestId).HasDatabaseName("IX_TherapistAssignments_Request");
        });
        modelBuilder.Entity<TherapistSession>().HasIndex(x => x.ConsultationRequestId).IsUnique().HasDatabaseName("UX_TherapistSessions_Request");
    }
}
