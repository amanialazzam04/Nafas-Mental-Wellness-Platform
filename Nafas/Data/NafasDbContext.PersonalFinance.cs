using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public DbSet<PersonalOnboardingPreference> PersonalOnboardingPreferences => Set<PersonalOnboardingPreference>();
    public DbSet<PersonalOnboardingGoal> PersonalOnboardingGoals => Set<PersonalOnboardingGoal>();
    public DbSet<PersonalOnboardingInterest> PersonalOnboardingInterests => Set<PersonalOnboardingInterest>();
    public DbSet<PersonalOnboardingActivity> PersonalOnboardingActivities => Set<PersonalOnboardingActivity>();
    public DbSet<TrustedContact> TrustedContacts => Set<TrustedContact>();
    public DbSet<TherapistConversation> TherapistConversations => Set<TherapistConversation>();
    public DbSet<TherapistMessage> TherapistMessages => Set<TherapistMessage>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<PlatformCommissionRate> PlatformCommissionRates => Set<PlatformCommissionRate>();
    public DbSet<TherapistSettlement> TherapistSettlements => Set<TherapistSettlement>();
    public DbSet<TherapistSettlementItem> TherapistSettlementItems => Set<TherapistSettlementItem>();

    private static void ConfigurePersonalFinance(ModelBuilder b)
    {
        b.Entity<PersonalOnboardingPreference>(e => {
            e.ToTable("PersonalOnboardingPreferences"); e.HasKey(x=>x.UserId);
            e.Property(x=>x.UserId).ValueGeneratedNever(); e.Property(x=>x.SupportStyle).HasMaxLength(20);
            e.HasOne<UserProfile>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<PersonalOnboardingGoal>(e => {
            e.ToTable("PersonalOnboardingGoals"); e.HasKey(x=>new{x.UserId,x.GoalCode}); e.Property(x=>x.GoalCode).HasMaxLength(40);
            e.HasOne<PersonalOnboardingPreference>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<PersonalOnboardingInterest>(e => {
            e.ToTable("PersonalOnboardingInterests"); e.HasKey(x=>new{x.UserId,x.InterestCode}); e.Property(x=>x.InterestCode).HasMaxLength(40);
            e.HasOne<PersonalOnboardingPreference>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<PersonalOnboardingActivity>(e => {
            e.ToTable("PersonalOnboardingActivities"); e.HasKey(x=>new{x.UserId,x.ActivityCode}); e.Property(x=>x.ActivityCode).HasMaxLength(40);
            e.HasOne<PersonalOnboardingPreference>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<TrustedContact>(e => {
            e.ToTable("TrustedContacts"); e.HasKey(x=>x.TrustedContactId);
            e.Property(x=>x.ContactName).HasMaxLength(100); e.Property(x=>x.ContactEmail).HasMaxLength(254);
            e.Property(x=>x.ContactPhone).HasMaxLength(30); e.Property(x=>x.Relationship).HasMaxLength(60);
            e.Property(x=>x.ConsentStatus).HasMaxLength(20); e.HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerUserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<TherapistConversation>(e => {
            e.ToTable("TherapistConversations"); e.HasKey(x=>x.ConversationId); e.HasIndex(x=>x.AssignmentId).IsUnique();
            e.HasOne<TherapistAssignment>().WithMany().HasForeignKey(x=>x.AssignmentId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<TherapistMessage>(e => {
            e.ToTable("TherapistMessages"); e.HasKey(x=>x.MessageId); e.Property(x=>x.MessageText).HasMaxLength(2000);
            e.HasOne<TherapistConversation>().WithMany().HasForeignKey(x=>x.ConversationId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.SenderUserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<ChatSession>().Property(x=>x.SupportMode).HasMaxLength(20);
        b.Entity<Payment>(e => {
            e.ToTable("Payments",t=>{t.HasTrigger("TR_Payments_Protect");t.HasTrigger("TR_Payment_Amounts_Validate");t.UseSqlOutputClause(false);}); e.HasKey(x=>x.PaymentId); e.Property(x=>x.Amount).HasPrecision(19,3);
            e.Property(x=>x.Currency).HasColumnType("char(3)"); e.Property(x=>x.Status).HasMaxLength(20); e.Property(x=>x.ProviderReference).HasMaxLength(200);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.PayingUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Subscription>().WithMany().HasForeignKey(x=>x.SubscriptionId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ConsultationRequest>().WithMany().HasForeignKey(x=>x.ConsultationRequestId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<GroupSessionParticipation>().WithMany().HasForeignKey(x=>x.GroupParticipationId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<Refund>(e => {
            e.ToTable("Refunds",t=>{t.HasTrigger("TR_Refunds_Protect");t.UseSqlOutputClause(false);}); e.HasKey(x=>x.RefundId); e.Property(x=>x.Amount).HasPrecision(19,3); e.Property(x=>x.Percentage).HasPrecision(5,2);
            e.Property(x=>x.Reason).HasMaxLength(1000); e.Property(x=>x.Status).HasMaxLength(20); e.Property(x=>x.ProviderRefundReference).HasMaxLength(200);
            e.HasOne<Payment>().WithMany().HasForeignKey(x=>x.PaymentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.RequestedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ReviewedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<PlatformCommissionRate>(e => {
            e.ToTable("PlatformCommissionRates",t=>{t.HasTrigger("TR_CommissionRates_Protect");t.UseSqlOutputClause(false);}); e.HasKey(x=>x.CommissionRateId); e.Property(x=>x.Percentage).HasPrecision(5,2);
            e.Property(x=>x.ChangeReason).HasMaxLength(1000); e.HasOne<User>().WithMany().HasForeignKey(x=>x.ConfiguredByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<TherapistSettlement>(e => {
            e.ToTable("TherapistSettlements",t=>{t.HasTrigger("TR_Settlements_Protect");t.UseSqlOutputClause(false);}); e.HasKey(x=>x.SettlementId);
            e.Property(x=>x.Status).HasMaxLength(20); e.Property(x=>x.PaymentReference).HasMaxLength(200);
            e.Property(x=>x.GrossAmount).HasPrecision(19,3); e.Property(x=>x.RefundAmount).HasPrecision(19,3);
            e.Property(x=>x.CommissionAmount).HasPrecision(19,3); e.Property(x=>x.NetAmount).HasPrecision(19,3);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.TherapistUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<User>().WithMany().HasForeignKey(x=>x.ReviewedByAdminUserId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<TherapistSettlementItem>(e => {
            e.ToTable("TherapistSettlementItems",t=>{t.HasTrigger("TR_SettlementItems_Protect");t.UseSqlOutputClause(false);}); e.HasKey(x=>x.SettlementItemId);
            e.Property(x=>x.CommissionPercentage).HasPrecision(5,2); e.Property(x=>x.GrossAmount).HasPrecision(19,3);
            e.Property(x=>x.RefundAmount).HasPrecision(19,3); e.Property(x=>x.CommissionAmount).HasPrecision(19,3); e.Property(x=>x.NetAmount).HasPrecision(19,3);
            e.HasOne<TherapistSettlement>().WithMany().HasForeignKey(x=>x.SettlementId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Payment>().WithMany().HasForeignKey(x=>x.PaymentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<PlatformCommissionRate>().WithMany().HasForeignKey(x=>x.CommissionRateId).OnDelete(DeleteBehavior.NoAction);
        });
        foreach(var entity in b.Model.GetEntityTypes().Where(e=>e.ClrType.Namespace=="Nafas.Models"))
            foreach(var p in entity.GetProperties().Where(p=>p.Name.EndsWith("Id",StringComparison.Ordinal)))
                if(p.GetColumnName()==p.Name) p.SetColumnName(p.Name[..^2]+"ID");
    }
}

