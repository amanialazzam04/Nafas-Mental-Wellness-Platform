using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public DbSet<AiProcessingConsentEvent> AiProcessingConsentEvents => Set<AiProcessingConsentEvent>();
    public DbSet<AiRequest> AiRequests => Set<AiRequest>();

    private static void ConfigureAiDevelopment(ModelBuilder b)
    {
        const string binary = "Latin1_General_100_BIN2";
        b.Entity<AiProcessingConsentEvent>(e =>
        {
            e.ToTable("AiProcessingConsentEvents");
            e.HasKey(x => x.EventId);
            e.Property(x => x.EventId).ValueGeneratedOnAdd();
            e.Property(x => x.FeatureCode).IsUnicode(false).HasMaxLength(32).UseCollation(binary);
            e.Property(x => x.ScopeVersion).IsUnicode(false).HasMaxLength(32).UseCollation(binary);
            e.Property(x => x.ChangedAtUtc).HasPrecision(7).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.DetachedAtUtc).HasPrecision(7);
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<AiRequest>(e =>
        {
            e.ToTable("AiRequests");
            e.HasKey(x => x.RequestId);
            e.Property(x => x.RequestId).ValueGeneratedNever();
            e.Property(x => x.FeatureCode).IsUnicode(false).HasMaxLength(32).UseCollation(binary);
            e.Property(x => x.ConsentScopeVersion).IsUnicode(false).HasMaxLength(32).UseCollation(binary);
            e.Property(x => x.State).IsUnicode(false).HasMaxLength(16).UseCollation(binary);
            e.Property(x => x.ResultCode).IsUnicode(false).HasMaxLength(32).UseCollation(binary);
            e.Property(x => x.ConsentDecision).HasDefaultValue((byte)1);
            e.Property(x => x.CreatedAtUtc).HasPrecision(7).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.ExpiresAtUtc).HasPrecision(7);
            e.Property(x => x.CompletedAtUtc).HasPrecision(7);
            e.Property(x => x.CancelRequestedAtUtc).HasPrecision(7);
            e.Property(x => x.RowVersion).IsRowVersion();
            // Composite ownership and consent constraints are maintained by the reviewed SQL scripts.
            // Avoid nullable alternate keys on detached consent history in EF.
        });
    }
}
