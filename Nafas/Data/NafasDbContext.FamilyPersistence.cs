using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public virtual DbSet<FamilyLearningProgress> FamilyLearningProgress => Set<FamilyLearningProgress>();
    public virtual DbSet<FamilyPracticeAttempt> FamilyPracticeAttempts => Set<FamilyPracticeAttempt>();
    public virtual DbSet<FamilySavedCareActivity> FamilySavedCareActivities => Set<FamilySavedCareActivity>();

    private static void ConfigureFamilyPersistence(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FamilyLearningProgress>(e =>
        {
            e.ToTable("FamilyLearningProgress");
            e.HasKey(x => new { x.UserId, x.ItemType, x.ItemKey }).HasName("PK_FamilyLearningProgress");
            e.Property(x => x.UserId).HasColumnName("UserID");
            e.Property(x => x.ItemKey).HasMaxLength(100);
            e.Property(x => x.CreatedAtUtc).HasPrecision(3).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.UpdatedAtUtc).HasPrecision(3).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.FirstViewedAtUtc).HasPrecision(3);
            e.Property(x => x.LastViewedAtUtc).HasPrecision(3);
            e.Property(x => x.CompletedAtUtc).HasPrecision(3);
            e.Property(x => x.BookmarkedAtUtc).HasPrecision(3);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_FLP_Users");
        });
        modelBuilder.Entity<FamilyPracticeAttempt>(e =>
        {
            e.ToTable("FamilyPracticeAttempts");
            e.HasKey(x => x.AttemptId).HasName("PK_FamilyPracticeAttempts");
            e.Property(x => x.AttemptId).HasColumnName("AttemptID").ValueGeneratedOnAdd();
            e.Property(x => x.UserId).HasColumnName("UserID");
            e.Property(x => x.ItemType).HasDefaultValue((byte)2);
            e.Property(x => x.ItemKey).HasMaxLength(100);
            e.Property(x => x.StartedAtUtc).HasPrecision(3).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.CompletedAtUtc).HasPrecision(3);
            e.HasIndex(x => new { x.UserId, x.ClientRequestId }).IsUnique().HasDatabaseName("UQ_FPA_Request");
            e.HasOne<FamilyLearningProgress>().WithMany().HasForeignKey(x => new { x.UserId, x.ItemType, x.ItemKey })
                .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_FPA_Progress");
        });
        modelBuilder.Entity<FamilySavedCareActivity>(e =>
        {
            e.ToTable("FamilySavedCareActivities");
            e.HasKey(x => new { x.UserId, x.ActivityKey }).HasName("PK_FamilySavedCareActivities");
            e.Property(x => x.UserId).HasColumnName("UserID");
            e.Property(x => x.ActivityKey).HasMaxLength(100);
            e.Property(x => x.SavedAtUtc).HasPrecision(3).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.CompletedAtUtc).HasPrecision(3);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_FSCA_Users");
        });
    }
}


