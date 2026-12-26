using Microsoft.EntityFrameworkCore;
using Nafas.Models;
namespace Nafas.Data;
public partial class NafasDbContext
{
 public DbSet<TherapistSessionRescheduleHistory> TherapistSessionRescheduleHistories => Set<TherapistSessionRescheduleHistory>();
 public DbSet<TherapistSettlementAdjustment> TherapistSettlementAdjustments => Set<TherapistSettlementAdjustment>();
 public DbSet<GroupSessionLifecycleHistory> GroupSessionLifecycleHistories => Set<GroupSessionLifecycleHistory>();
 private static void ConfigureClosure(ModelBuilder b)
 {
  b.Entity<AppointmentProposal>(e=>{
   e.Property(x=>x.ReplacesSessionId).HasColumnName("ReplacesSessionID");
   e.HasIndex(x=>x.ReplacesSessionId).HasDatabaseName("IX_AppointmentProposals_ReplacesSession");
   e.HasOne<TherapistSession>().WithMany().HasForeignKey(x=>x.ReplacesSessionId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AppointmentProposals_ReplacesSession");
  });
  b.Entity<TherapistSessionRescheduleHistory>(e=>{
   e.ToTable("TherapistSessionRescheduleHistory",t=>{t.HasTrigger("TR_RescheduleHistory_Protect");t.UseSqlOutputClause(false);t.HasCheckConstraint("CK_Reschedule_Proposals","PreviousProposalID<>ReplacementProposalID");});
   e.HasKey(x=>x.RescheduleId); e.Property(x=>x.RescheduleId).HasColumnName("RescheduleID");
   e.Property(x=>x.SessionId).HasColumnName("SessionID");e.Property(x=>x.PreviousProposalId).HasColumnName("PreviousProposalID");e.Property(x=>x.ReplacementProposalId).HasColumnName("ReplacementProposalID");
   e.Property(x=>x.ChangedAt).HasColumnType("datetime2(7)").HasDefaultValueSql("sysutcdatetime()");
   e.HasOne<TherapistSession>().WithMany().HasForeignKey(x=>x.SessionId).OnDelete(DeleteBehavior.NoAction);
   e.HasOne<AppointmentProposal>().WithMany().HasForeignKey(x=>x.PreviousProposalId).OnDelete(DeleteBehavior.NoAction);
   e.HasOne<AppointmentProposal>().WithMany().HasForeignKey(x=>x.ReplacementProposalId).OnDelete(DeleteBehavior.NoAction);
   e.HasIndex(x=>x.ReplacementProposalId).IsUnique().HasDatabaseName("UQ_Reschedule_Replacement");
   e.HasIndex(x=>new{x.SessionId,x.RescheduleId}).HasDatabaseName("IX_Reschedule_Session");
  });
  b.Entity<TherapistSettlementAdjustment>(e=>{
   e.ToTable("TherapistSettlementAdjustments",t=>{t.HasTrigger("TR_SettlementAdjustments_Protect");t.UseSqlOutputClause(false);
    t.HasCheckConstraint("CK_SettlementAdjustments_Amounts","GrossAdjustment<0 AND CommissionAdjustment<=0 AND NetAdjustment<=0 AND NetAdjustment=GrossAdjustment-CommissionAdjustment AND ABS(CommissionAdjustment)<=ABS(GrossAdjustment)");});
   e.HasKey(x=>x.AdjustmentId);e.Property(x=>x.AdjustmentId).HasColumnName("AdjustmentID");
   e.Property(x=>x.SettlementId).HasColumnName("SettlementID");e.Property(x=>x.OriginalSettlementItemId).HasColumnName("OriginalSettlementItemID");e.Property(x=>x.RefundId).HasColumnName("RefundID");
   e.Property(x=>x.GrossAdjustment).HasPrecision(19,3);e.Property(x=>x.CommissionAdjustment).HasPrecision(19,3);e.Property(x=>x.NetAdjustment).HasPrecision(19,3);
   e.Property(x=>x.CreatedAt).HasColumnType("datetime2(7)").HasDefaultValueSql("sysutcdatetime()");
   e.HasOne<TherapistSettlement>().WithMany().HasForeignKey(x=>x.SettlementId).OnDelete(DeleteBehavior.NoAction);
   e.HasOne<TherapistSettlementItem>().WithMany().HasForeignKey(x=>x.OriginalSettlementItemId).OnDelete(DeleteBehavior.NoAction);
   e.HasOne<Refund>().WithMany().HasForeignKey(x=>x.RefundId).OnDelete(DeleteBehavior.NoAction);
   e.HasIndex(x=>x.RefundId).IsUnique();e.HasIndex(x=>x.OriginalSettlementItemId).HasDatabaseName("IX_SettlementAdjustments_Item");
   e.HasIndex(x=>x.SettlementId).HasDatabaseName("IX_SettlementAdjustments_Settlement");
  });
  b.Entity<TherapistSettlement>().Property(x=>x.AdjustmentNetAmount).HasPrecision(19,3).HasDefaultValue(0m);
  b.Entity<GroupSession>(e=>{e.Property(x=>x.LifecycleStatus).HasMaxLength(20).HasDefaultValue("Open");
   e.ToTable("GroupSessions",t=>t.HasCheckConstraint("CK_GroupSessions_Lifecycle","LifecycleStatus IN(N'Open',N'Completed',N'Cancelled')"));});
  b.Entity<GroupSessionLifecycleHistory>(e=>{
   e.ToTable("GroupSessionLifecycleHistory",t=>{t.HasTrigger("TR_GroupLifecycle_Protect");t.UseSqlOutputClause(false);
    t.HasCheckConstraint("CK_GroupLifecycle_Decision","Decision IN(N'Completed',N'Cancelled') AND (Decision<>N'Cancelled' OR (Reason IS NOT NULL AND LEN(LTRIM(RTRIM(Reason)))>0))");});
   e.HasKey(x=>x.LifecycleEventId);e.Property(x=>x.LifecycleEventId).HasColumnName("LifecycleEventID");
   e.Property(x=>x.GroupSessionId).HasColumnName("GroupSessionID");e.Property(x=>x.ActorUserId).HasColumnName("ActorUserID");
   e.Property(x=>x.Decision).HasMaxLength(20);e.Property(x=>x.Reason).HasMaxLength(1000);e.Property(x=>x.ChangedAt).HasColumnType("datetime2(7)").HasDefaultValueSql("sysutcdatetime()");
   e.HasOne<GroupSession>().WithMany().HasForeignKey(x=>x.GroupSessionId).OnDelete(DeleteBehavior.NoAction);
   e.HasOne<User>().WithMany().HasForeignKey(x=>x.ActorUserId).OnDelete(DeleteBehavior.NoAction);
   e.HasIndex(x=>x.GroupSessionId).IsUnique();
  });
  b.Entity<Notification>(e=>{
   e.Property(x=>x.SafetyAlertReviewId).HasColumnName("SafetyAlertReviewID");
   e.HasOne<SafetyAlertReview>().WithMany().HasForeignKey(x=>x.SafetyAlertReviewId).OnDelete(DeleteBehavior.NoAction);
   e.HasIndex(x=>x.SafetyAlertReviewId).IsUnique().HasFilter("[SafetyAlertReviewID] IS NOT NULL").HasDatabaseName("UX_Notifications_SafetyReview");
   e.Property(x=>x.SettlementId).HasColumnName("SettlementID");
   e.HasOne<TherapistSettlement>().WithMany().HasForeignKey(x=>x.SettlementId).OnDelete(DeleteBehavior.NoAction);
   e.HasIndex(x=>new{x.SettlementId,x.RecipientUserId,x.ResourceKey}).IsUnique().HasFilter("[SettlementID] IS NOT NULL").HasDatabaseName("UX_Notifications_SettlementEvent");
  });
 }
}
