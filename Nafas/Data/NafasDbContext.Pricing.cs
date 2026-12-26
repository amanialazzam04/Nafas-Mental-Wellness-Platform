using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public virtual DbSet<TherapistPriceProposal> TherapistPriceProposals { get; set; }
    public virtual DbSet<TherapistPriceReviewHistory> TherapistPriceReviewHistories { get; set; }

    private static void ConfigurePricing(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TherapistPriceProposal>(e =>
        {
            e.ToTable("TherapistPriceProposals", t =>
            {
                t.HasTrigger("TR_TherapistPriceProposals_Immutable");
                t.UseSqlOutputClause(false);
                t.HasCheckConstraint("CK_PriceProposals_Service", "[ServiceType] IN (N'Individual',N'Family',N'Group')");
                t.HasCheckConstraint("CK_PriceProposals_Amount", "[Amount] > 0");
                t.HasCheckConstraint("CK_PriceProposals_Currency", "[Currency] = 'JOD'");
                t.HasCheckConstraint("CK_PriceProposals_Duration", "[DurationMinutes] > 0");
            });
            e.HasKey(x => x.PriceProposalId);
            e.Property(x => x.PriceProposalId).HasColumnName("PriceProposalID");
            e.Property(x => x.TherapistUserId).HasColumnName("TherapistUserID");
            e.Property(x => x.ServiceType).HasMaxLength(20);
            e.Property(x => x.Amount).HasPrecision(11, 3);
            e.Property(x => x.Currency).HasColumnType("char(3)");
            e.Property(x => x.SubmittedAt).HasPrecision(7).HasDefaultValueSql("sysutcdatetime()");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.TherapistUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_PriceProposals_Users");
            e.HasIndex(x => new { x.TherapistUserId, x.ServiceType, x.SubmittedAt, x.PriceProposalId })
                .IsDescending(false, false, true, true).HasDatabaseName("IX_PriceProposals_TherapistService");
        });
        modelBuilder.Entity<TherapistPriceReviewHistory>(e =>
        {
            e.ToTable("TherapistPriceReviewHistory", t =>
            {
                t.HasTrigger("TR_TherapistPriceReviewHistory_Immutable");
                t.UseSqlOutputClause(false);
                t.HasCheckConstraint("CK_PriceReviews_Decision", "[Decision] IN (N'Approved',N'Rejected',N'NeedsChanges',N'Withdrawn')");
                t.HasCheckConstraint("CK_PriceReviews_Reason", "[Decision] = N'Approved' OR ([ReviewNotes] IS NOT NULL AND LEN(LTRIM(RTRIM([ReviewNotes]))) > 0)");
            });
            e.HasKey(x => x.PriceReviewId);
            e.Property(x => x.PriceReviewId).HasColumnName("PriceReviewID");
            e.Property(x => x.PriceProposalId).HasColumnName("PriceProposalID");
            e.Property(x => x.ReviewedByAdminUserId).HasColumnName("ReviewedByAdminUserID");
            e.Property(x => x.Decision).HasMaxLength(20);
            e.Property(x => x.ReviewNotes).HasMaxLength(1000);
            e.Property(x => x.ReviewedAt).HasPrecision(7).HasDefaultValueSql("sysutcdatetime()");
            e.HasOne<TherapistPriceProposal>().WithMany().HasForeignKey(x => x.PriceProposalId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_PriceReviews_Proposals");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.ReviewedByAdminUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_PriceReviews_Users");
            e.HasIndex(x => new { x.PriceProposalId, x.Decision }).IsUnique().HasDatabaseName("UX_PriceReviews_ProposalDecision");
            e.HasIndex(x => x.PriceProposalId, "UX_PriceReviews_InitialDecision").IsUnique().HasFilter("[Decision] IN (N'Approved',N'Rejected',N'NeedsChanges')");
            e.HasIndex(x => new { x.PriceProposalId, x.ReviewedAt, x.PriceReviewId })
                .IsDescending(false, true, true).HasDatabaseName("IX_PriceReviews_ProposalTime");
            e.HasIndex(x => x.ReviewedByAdminUserId).HasDatabaseName("IX_PriceReviews_Admin");
        });
        modelBuilder.Entity<ConsultationRequest>(e =>
        {
            e.ToTable("ConsultationRequests", t =>
            {
                t.HasTrigger("TR_ConsultationRequests_PriceSnapshot");
                t.UseSqlOutputClause(false);
                t.HasCheckConstraint("CK_ConsultationRequests_PriceSnapshot",
                    "([PriceReviewID] IS NULL AND [PriceAmountSnapshot] IS NULL AND [PriceCurrencySnapshot] IS NULL AND [DurationMinutesSnapshot] IS NULL) OR ([PriceReviewID] IS NOT NULL AND [PriceAmountSnapshot] IS NOT NULL AND [PriceAmountSnapshot] > 0 AND [PriceCurrencySnapshot] IS NOT NULL AND [PriceCurrencySnapshot] = 'JOD' AND [DurationMinutesSnapshot] IS NOT NULL AND [DurationMinutesSnapshot] > 0)");
            });
            e.Property(x => x.PriceReviewId).HasColumnName("PriceReviewID");
            e.Property(x => x.PriceAmountSnapshot).HasPrecision(11, 3);
            e.Property(x => x.PriceCurrencySnapshot).HasColumnType("char(3)");
            e.HasOne<TherapistPriceReviewHistory>().WithMany().HasForeignKey(x => x.PriceReviewId)
                .OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_ConsultationRequests_PriceReview");
            e.HasIndex(x => x.PriceReviewId).HasDatabaseName("IX_ConsultationRequests_PriceReview").HasFilter("[PriceReviewID] IS NOT NULL");
        });
    }
}
