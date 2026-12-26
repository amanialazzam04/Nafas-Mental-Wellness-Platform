using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext
{
    public virtual DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
    public virtual DbSet<Subscription> Subscriptions { get; set; }
    public virtual DbSet<FamilyConnectionPermissionHistory> FamilyConnectionPermissionHistories { get; set; }
    public virtual DbSet<FamilySupportMessage> FamilySupportMessages { get; set; }
    public virtual DbSet<Notification> Notifications { get; set; }
    public virtual DbSet<NotificationPreference> NotificationPreferences { get; set; }
    public virtual DbSet<FamilyOnboardingPreference> FamilyOnboardingPreferences { get; set; }
    public virtual DbSet<FamilyOnboardingGoal> FamilyOnboardingGoals { get; set; }
    public virtual DbSet<ConsultationRequestConsentHistory> ConsultationRequestConsentHistories { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        ConfigureFamilyPersistence(modelBuilder);
        ConfigureAppointments(modelBuilder);
        ConfigureClosure(modelBuilder);
        ConfigureAdminContent(modelBuilder);
        ConfigurePricing(modelBuilder);
        ConfigureConsultations(modelBuilder);
        ConfigureClinicalSafetyGroups(modelBuilder);
        ConfigureTherapistCompletion(modelBuilder);
        ConfigurePersonalFinance(modelBuilder);
        ConfigureMedia(modelBuilder);
        ConfigureAiDevelopment(modelBuilder);
        // Trigger-bearing safety relationship tables require trigger-aware SQL Server writes.
        modelBuilder.Entity<FamilyConnection>().ToTable(t => t.UseSqlOutputClause(false));
        modelBuilder.Entity<FamilyConnectionPermissionHistory>().ToTable(t => t.UseSqlOutputClause(false));
        modelBuilder.Entity<Notification>().ToTable(t => t.UseSqlOutputClause(false));
        modelBuilder.Entity<SubscriptionPlan>(entity =>
        {
            entity.ToTable("SubscriptionPlans", table =>
            {
                table.HasTrigger("TR_SubscriptionPlans_ProtectVersions");
                table.HasTrigger("TR_SubscriptionPlans_NoOverlap");
                table.UseSqlOutputClause(false);
                table.HasCheckConstraint("CK_SubscriptionPlans_Code", "LEN(LTRIM(RTRIM([PlanCode]))) > 0");
                table.HasCheckConstraint("CK_SubscriptionPlans_Version", "[PlanVersion] > 0");
                table.HasCheckConstraint("CK_SubscriptionPlans_Type", "[SubscriptionType] IN (N'Personal', N'Family')");
                table.HasCheckConstraint("CK_SubscriptionPlans_BillingPeriod", "LEN(LTRIM(RTRIM([BillingPeriodCode]))) > 0");
                table.HasCheckConstraint("CK_SubscriptionPlans_Price", "[Price] >= 0");
                table.HasCheckConstraint("CK_SubscriptionPlans_Status", "[PlanStatus] IN (N'Draft', N'Approved', N'Retired')");
                table.HasCheckConstraint("CK_SubscriptionPlans_EffectivePeriod", "[EffectiveTo] IS NULL OR [EffectiveTo] > [EffectiveFrom]");
                table.HasCheckConstraint("CK_SubscriptionPlans_Approval", "([PlanStatus] = N'Draft' AND [ApprovedByAdminUserID] IS NULL AND [ApprovedAt] IS NULL) OR ([PlanStatus] IN (N'Approved', N'Retired') AND [ApprovedByAdminUserID] IS NOT NULL AND [ApprovedAt] IS NOT NULL)");
            });
            entity.HasKey(x => x.PlanId).HasName("PK_SubscriptionPlans");
            entity.HasAlternateKey(x => new { x.PlanId, x.SubscriptionType }).HasName("UQ_SubscriptionPlans_Plan_Type");
            entity.HasIndex(x => new { x.PlanCode, x.PlanVersion }).IsUnique().HasDatabaseName("UQ_SubscriptionPlans_Code_Version");
            entity.HasIndex(x => x.PlanCode).IsUnique().HasFilter("([PlanStatus]=N'Approved')").HasDatabaseName("UX_SubscriptionPlans_OneApprovedVersion");
            entity.HasIndex(x => new { x.SubscriptionType, x.BillingPeriodCode, x.PlanStatus, x.EffectiveFrom }).HasDatabaseName("IX_SubscriptionPlans_Type_Period_Status");
            entity.Property(x => x.PlanId).HasColumnName("PlanID");
            entity.Property(x => x.PlanCode).HasMaxLength(60);
            entity.Property(x => x.SubscriptionType).HasMaxLength(20);
            entity.Property(x => x.BillingPeriodCode).HasMaxLength(30);
            entity.Property(x => x.Price).HasColumnType("decimal(11,3)");
            entity.Property(x => x.CurrencyCode).HasColumnType("char(3)").IsUnicode(false).IsFixedLength();
            entity.Property(x => x.PlanStatus).HasMaxLength(20).HasDefaultValue("Draft", "DF_SubscriptionPlans_PlanStatus");
            entity.Property(x => x.EffectiveFrom).HasColumnType("datetime2(7)");
            entity.Property(x => x.EffectiveTo).HasColumnType("datetime2(7)");
            entity.Property(x => x.CreatedByAdminUserId).HasColumnName("CreatedByAdminUserID");
            entity.Property(x => x.ApprovedByAdminUserId).HasColumnName("ApprovedByAdminUserID");
            entity.Property(x => x.ApprovedAt).HasColumnType("datetime2(7)");
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_SubscriptionPlans_CreatedAt");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedByAdminUserId).HasConstraintName("FK_SubscriptionPlans_CreatedBy");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.ApprovedByAdminUserId).HasConstraintName("FK_SubscriptionPlans_ApprovedBy");
        });

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.ToTable("Subscriptions", table =>
            {
                table.HasTrigger("TR_Subscriptions_ProtectTrial"); table.UseSqlOutputClause(false);
                table.HasCheckConstraint("CK_Subscriptions_Type", "[SubscriptionType] IN (N'Personal', N'Family')");
                table.HasCheckConstraint("CK_Subscriptions_Status", "[SubscriptionStatus] IN (N'Pending', N'Trial', N'Active', N'Expired', N'Cancelled')");
                table.HasCheckConstraint("CK_Subscriptions_Validity", "[ValidTo] IS NULL OR [ValidFrom] IS NULL OR [ValidTo] > [ValidFrom]");
                table.HasCheckConstraint("CK_Subscriptions_CurrentState", "([IsCurrent] = 1 AND [SubscriptionStatus] IN (N'Trial', N'Active')) OR ([IsCurrent] = 0 AND [SubscriptionStatus] NOT IN (N'Trial', N'Active'))");
                table.HasCheckConstraint("CK_Subscriptions_Activation", "([SubscriptionStatus] IN (N'Trial', N'Active') AND [ActivatedAt] IS NOT NULL AND NULLIF(LTRIM(RTRIM([ActivationSource])), N'') IS NOT NULL AND [ValidFrom] IS NOT NULL) OR ([SubscriptionStatus] = N'Pending' AND [ActivatedAt] IS NULL AND [ActivationSource] IS NULL AND [ValidFrom] IS NULL AND [ValidTo] IS NULL AND [TrialEndsAt] IS NULL) OR [SubscriptionStatus] IN (N'Expired', N'Cancelled')");
                table.HasCheckConstraint("CK_Subscriptions_ThreeDayPersonalTrial", "[SubscriptionStatus] <> N'Trial' OR ([SubscriptionType] = N'Personal' AND [TrialEndsAt] IS NOT NULL AND [ValidFrom] IS NOT NULL AND [ValidTo] = [TrialEndsAt] AND [TrialEndsAt] = DATEADD(day, 3, [ValidFrom]))");
            });
            entity.HasKey(x => x.SubscriptionId).HasName("PK_Subscriptions");
            entity.HasIndex(x => new { x.UserId, x.SubscriptionType }).IsUnique().HasFilter("([IsCurrent]=(1))").HasDatabaseName("UX_Subscriptions_OneCurrentPerType");
            entity.HasIndex(x => x.PaymentReference).IsUnique().HasFilter("([PaymentReference] IS NOT NULL)").HasDatabaseName("UX_Subscriptions_PaymentReference");
            entity.HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true).HasDatabaseName("IX_Subscriptions_User_CreatedAt");
            entity.HasIndex(x => new { x.PlanId, x.SubscriptionType }).HasDatabaseName("IX_Subscriptions_Plan");
            entity.Property(x => x.SubscriptionId).HasColumnName("SubscriptionID");
            entity.Property(x => x.UserId).HasColumnName("UserID");
            entity.Property(x => x.PlanId).HasColumnName("PlanID");
            entity.Property(x => x.SubscriptionType).HasMaxLength(20);
            entity.Property(x => x.SubscriptionStatus).HasMaxLength(20).HasDefaultValue("Pending", "DF_Subscriptions_Status");
            entity.Property(x => x.IsCurrent).HasDefaultValue(false, "DF_Subscriptions_IsCurrent");
            entity.Property(x => x.ActivationSource).HasMaxLength(40);
            entity.Property(x => x.PaymentReference).HasMaxLength(200);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Subscriptions_CreatedAt");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_Subscriptions_User");
            entity.HasOne<SubscriptionPlan>().WithMany().HasPrincipalKey(x => new { x.PlanId, x.SubscriptionType }).HasForeignKey(x => new { x.PlanId, x.SubscriptionType }).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_Subscriptions_PlanType");
        });

        modelBuilder.Entity<FamilyConnectionPermissionHistory>(entity =>
        {
            entity.ToTable("FamilyConnectionPermissionHistory", table =>
            {
                table.HasCheckConstraint("CK_FamilyConnectionPermissionHistory_Type", "[PermissionType] IN (N'SupportMessages', N'SafetyAlerts', N'ConsultationRequests')");
                table.HasCheckConstraint("CK_FamilyConnectionPermissionHistory_Action", "[PermissionAction] IN (N'Enabled', N'Revoked')");
            });
            entity.HasKey(x => x.PermissionEventId).HasName("PK_FamilyConnectionPermissionHistory");
            entity.HasAlternateKey(x => new { x.PermissionEventId, x.ConnectionId }).HasName("UQ_FamilyConnectionPermissionHistory_Event_Connection");
            entity.HasIndex(x => new { x.ConnectionId, x.PermissionType, x.ChangedAt, x.PermissionEventId }).IsDescending(false, false, true, true).HasDatabaseName("IX_FamilyConnectionPermissionHistory_Latest");
            entity.Property(x => x.PermissionEventId).HasColumnName("PermissionEventID");
            entity.Property(x => x.ConnectionId).HasColumnName("ConnectionID");
            entity.Property(x => x.PermissionType).HasMaxLength(30);
            entity.Property(x => x.PermissionAction).HasMaxLength(10);
            entity.Property(x => x.ChangedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_FamilyConnectionPermissionHistory_ChangedAt");
            entity.Property(x => x.ChangedByUserId).HasColumnName("ChangedByUserID");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilyConnectionPermissionHistory_ChangedBy");
            entity.HasOne<FamilyConnection>().WithMany().HasForeignKey(x => x.ConnectionId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilyConnectionPermissionHistory_Connection");
            entity.HasOne<FamilyConnection>().WithMany().HasPrincipalKey(x => new { x.ConnectionId, x.PersonalUserId }).HasForeignKey(x => new { x.ConnectionId, x.ChangedByUserId }).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilyConnectionPermissionHistory_PersonalOwner");
        });

        modelBuilder.Entity<FamilySupportMessage>(entity =>
        {
            entity.ToTable("FamilySupportMessages", table =>
            {
                table.HasCheckConstraint("CK_FamilySupportMessages_Code", "[MessageCode] IN (N'HereForYou', N'TakeYourTime', N'ThinkingOfYou', N'NotAlone', N'ProudOfYou', N'OneStepAtATime')");
                table.HasCheckConstraint("CK_FamilySupportMessages_Timestamps", "([ReadAt] IS NULL OR [ReadAt] >= [SentAt]) AND ([DismissedAt] IS NULL OR [DismissedAt] >= [SentAt]) AND ([AppreciatedAt] IS NULL OR [AppreciatedAt] >= [SentAt])");
            });
            entity.HasKey(x => x.FamilySupportMessageId).HasName("PK_FamilySupportMessages");
            entity.HasIndex(x => new { x.ConnectionId, x.SentAt }).HasDatabaseName("IX_FamilySupportMessages_Connection_SentAt");
            entity.Property(x => x.FamilySupportMessageId).HasColumnName("FamilySupportMessageID");
            entity.Property(x => x.ConnectionId).HasColumnName("ConnectionID");
            entity.Property(x => x.SenderUserId).HasColumnName("SenderUserID");
            entity.Property(x => x.RecipientUserId).HasColumnName("RecipientUserID");
            entity.Property(x => x.MessageCode).HasMaxLength(30);
            entity.Property(x => x.SentAt).HasDefaultValueSql("(sysutcdatetime())", "DF_FamilySupportMessages_SentAt");
            entity.HasOne<FamilyConnection>().WithMany().HasPrincipalKey(x => new { x.ConnectionId, x.FamilyUserId, x.PersonalUserId }).HasForeignKey(x => new { x.ConnectionId, x.SenderUserId, x.RecipientUserId }).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilySupportMessages_ConnectionParticipants");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications", table =>
            {
            table.HasCheckConstraint("CK_Notifications_TypeReferences", """
([SupportTicketID] IS NULL AND [ModerationReportID] IS NULL AND (([SupportTicketID] IS NULL AND [ModerationReportID] IS NULL AND ([GroupSessionID] IS NULL AND [ParticipationID] IS NULL AND (([NotificationType]=N'ConnectionDecision' OR [NotificationType]=N'ConnectionRequest') AND [ConnectionID] IS NOT NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL OR [NotificationType]=N'PermissionChanged' AND [ConnectionID] IS NULL AND [PermissionEventID] IS NOT NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL OR [NotificationType]=N'PermissionChanged' AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NOT NULL AND ([ResourceKey]=N'family.consent.activity-summary.revoked' OR [ResourceKey]=N'family.consent.activity-summary.granted' OR [ResourceKey]=N'family.consent.mood-summary.revoked' OR [ResourceKey]=N'family.consent.mood-summary.granted') AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL OR [NotificationType]=N'SupportMessage' AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NOT NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL OR [NotificationType]=N'ConsultationUpdate' AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NOT NULL AND [SubscriptionID] IS NULL OR [NotificationType]=N'SubscriptionUpdate' AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NOT NULL OR ([NotificationType]=N'EducationalTip' OR [NotificationType]=N'GeneralSafety') AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL) OR [NotificationType]=N'GroupReview' AND [GroupSessionID] IS NOT NULL AND [ParticipationID] IS NULL AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL OR [NotificationType]=N'GroupParticipation' AND [GroupSessionID] IS NOT NULL AND [ParticipationID] IS NOT NULL AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL) OR [NotificationType]=N'SupportTicketUpdate' AND [SupportTicketID] IS NOT NULL AND [ModerationReportID] IS NULL AND [GroupSessionID] IS NULL AND [ParticipationID] IS NULL AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL AND ([ResourceKey]=N'support.closed' OR [ResourceKey]=N'support.resolved' OR [ResourceKey]=N'support.in-review' OR [ResourceKey]=N'support.created') OR [NotificationType]=N'ModerationUpdate' AND [ModerationReportID] IS NOT NULL AND [SupportTicketID] IS NULL AND [GroupSessionID] IS NULL AND [ParticipationID] IS NULL AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL AND ([ResourceKey]=N'moderation.dismissed' OR [ResourceKey]=N'moderation.resolved' OR [ResourceKey]=N'moderation.created')))) OR ([NotificationType]=N'SupportTicketUpdate' AND [SupportTicketID] IS NOT NULL AND [ModerationReportID] IS NULL AND [GroupSessionID] IS NULL AND [ParticipationID] IS NULL AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL AND [ResourceKey] IN (N'support.created',N'support.in-review',N'support.resolved',N'support.closed')) OR ([NotificationType]=N'ModerationUpdate' AND [ModerationReportID] IS NOT NULL AND [SupportTicketID] IS NULL AND [GroupSessionID] IS NULL AND [ParticipationID] IS NULL AND [ConnectionID] IS NULL AND [PermissionEventID] IS NULL AND [FamilySharingConsentEventID] IS NULL AND [FamilySupportMessageID] IS NULL AND [ConsultationRequestID] IS NULL AND [SubscriptionID] IS NULL AND [ResourceKey] IN (N'moderation.created',N'moderation.resolved',N'moderation.dismissed'))
""");
                table.HasCheckConstraint("CK_Notifications_Timestamps", "([ReadAt] IS NULL OR [ReadAt] >= [CreatedAt]) AND ([DismissedAt] IS NULL OR [DismissedAt] >= [CreatedAt])");
            });
            entity.HasKey(x => x.NotificationId).HasName("PK_Notifications");
            entity.HasIndex(x => new { x.RecipientUserId, x.CreatedAt }).IsDescending(false, true).HasDatabaseName("IX_Notifications_Recipient_CreatedAt");
            entity.HasIndex(x => x.FamilySharingConsentEventId).IsUnique().HasFilter("[FamilySharingConsentEventID] IS NOT NULL").HasDatabaseName("UX_Notifications_FamilySharingConsentEvent");
            entity.Property(x => x.NotificationId).HasColumnName("NotificationID");
            entity.Property(x => x.RecipientUserId).HasColumnName("RecipientUserID");
            entity.Property(x => x.NotificationType).HasMaxLength(30);
            entity.Property(x => x.ResourceKey).HasMaxLength(200);
            entity.Property(x => x.ConnectionId).HasColumnName("ConnectionID");
            entity.Property(x => x.PermissionEventId).HasColumnName("PermissionEventID");
            entity.Property(x => x.FamilySharingConsentEventId).HasColumnName("FamilySharingConsentEventID");
            entity.Property(x => x.FamilySupportMessageId).HasColumnName("FamilySupportMessageID");
            entity.Property(x => x.ConsultationRequestId).HasColumnName("ConsultationRequestID");
            entity.Property(x => x.SubscriptionId).HasColumnName("SubscriptionID");
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Notifications_CreatedAt");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_Notifications_Recipient");
            entity.HasOne<FamilyConnection>().WithMany().HasForeignKey(x => x.ConnectionId).HasConstraintName("FK_Notifications_Connection");
            entity.HasOne<FamilyConnectionPermissionHistory>().WithMany().HasForeignKey(x => x.PermissionEventId).HasConstraintName("FK_Notifications_PermissionEvent");
            entity.HasOne<FamilySharingConsentHistory>().WithMany().HasForeignKey(x => x.FamilySharingConsentEventId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_Notifications_FamilySharingConsentEvent");
            entity.HasOne<FamilySupportMessage>().WithMany().HasForeignKey(x => x.FamilySupportMessageId).HasConstraintName("FK_Notifications_SupportMessage");
            entity.HasOne<ConsultationRequest>().WithMany().HasForeignKey(x => x.ConsultationRequestId).HasConstraintName("FK_Notifications_ConsultationRequest");
            entity.Property(x=>x.SupportTicketId).HasColumnName("SupportTicketID");
            entity.Property(x=>x.ModerationReportId).HasColumnName("ModerationReportID");
            entity.HasOne<SupportTicket>().WithMany().HasForeignKey(x=>x.SupportTicketId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Notifications_SupportTicket");
            entity.HasOne<ModerationReport>().WithMany().HasForeignKey(x=>x.ModerationReportId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Notifications_ModerationReport");
            entity.HasIndex(x=>new{x.RecipientUserId,x.SupportTicketId,x.ResourceKey}).IsUnique().HasFilter("[SupportTicketID] IS NOT NULL").HasDatabaseName("UX_Notifications_TicketEvent");
            entity.HasIndex(x=>new{x.RecipientUserId,x.ModerationReportId,x.ResourceKey}).IsUnique().HasFilter("[ModerationReportID] IS NOT NULL").HasDatabaseName("UX_Notifications_ReportEvent");
            entity.HasOne<Subscription>().WithMany().HasForeignKey(x => x.SubscriptionId).HasConstraintName("FK_Notifications_Subscription");
        });

        modelBuilder.Entity<NotificationPreference>(entity =>
        {
            entity.ToTable("NotificationPreferences", table =>
            {
                table.HasCheckConstraint("CK_NotificationPreferences_Type", "[NotificationType] IN (N'ConnectionRequest', N'ConnectionDecision', N'PermissionChanged', N'SupportMessage', N'ConsultationUpdate', N'SubscriptionUpdate', N'GeneralSafety', N'EducationalTip', N'GroupReview', N'GroupParticipation')");
                table.HasCheckConstraint("CK_NotificationPreferences_MandatoryEnabled", "[NotificationType] = N'EducationalTip' OR [IsEnabled] = 1");
            });
            entity.HasKey(x => new { x.UserId, x.NotificationType }).HasName("PK_NotificationPreferences");
            entity.Property(x => x.UserId).HasColumnName("UserID");
            entity.Property(x => x.NotificationType).HasMaxLength(30);
            entity.Property(x => x.IsEnabled).HasDefaultValue(true, "DF_NotificationPreferences_IsEnabled");
            entity.Property(x => x.UpdatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_NotificationPreferences_UpdatedAt");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_NotificationPreferences_User");
        });

        modelBuilder.Entity<FamilyOnboardingPreference>(entity =>
        {
            entity.ToTable("FamilyOnboardingPreferences", table => table.HasCheckConstraint("CK_FamilyOnboardingPreferences_SupportingRole", "[SupportingRole] IS NULL OR [SupportingRole] IN (N'A family member', N'A friend', N'A partner', N'Someone else', N'I am here to learn')"));
            entity.HasKey(x => x.UserId).HasName("PK_FamilyOnboardingPreferences");
            entity.Property(x => x.UserId).HasColumnName("UserID").ValueGeneratedNever();
            entity.Property(x => x.SupportingRole).HasMaxLength(60);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_FamilyOnboardingPreferences_CreatedAt");
            entity.Property(x => x.UpdatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_FamilyOnboardingPreferences_UpdatedAt");
            entity.HasOne<UserProfile>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilyOnboardingPreferences_UserProfile");
        });

        modelBuilder.Entity<FamilyOnboardingGoal>(entity =>
        {
            entity.ToTable("FamilyOnboardingGoals", table => table.HasCheckConstraint("CK_FamilyOnboardingGoals_GoalCode", "[GoalCode] IN (N'Understanding depression', N'Understanding anxiety', N'Improving communication', N'Providing emotional support', N'Understanding crisis situations', N'Taking care of myself while supporting others')"));
            entity.HasKey(x => new { x.UserId, x.GoalCode }).HasName("PK_FamilyOnboardingGoals");
            entity.Property(x => x.UserId).HasColumnName("UserID");
            entity.Property(x => x.GoalCode).HasMaxLength(100);
            entity.Property(x => x.SelectedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_FamilyOnboardingGoals_SelectedAt");
            entity.HasOne<FamilyOnboardingPreference>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilyOnboardingGoals_Preferences");
        });

        modelBuilder.Entity<ConsultationRequestConsentHistory>(entity =>
        {
            entity.ToTable("ConsultationRequestConsentHistory", table =>
            {
                table.HasCheckConstraint("CK_ConsultationRequestConsentHistory_Decision", "[ConsentDecision] IN (N'Approved', N'Rejected', N'Revoked')");
                table.HasCheckConstraint("CK_ConsultationRequestConsentHistory_BeneficiaryActor", "[ChangedByUserID] = [PersonalUserID]");
            });
            entity.HasKey(x => x.ConsentEventId).HasName("PK_ConsultationRequestConsentHistory");
            entity.HasIndex(x => new { x.ConsultationRequestId, x.ChangedAt, x.ConsentEventId }).IsDescending(false, true, true).HasDatabaseName("IX_ConsultationRequestConsentHistory_Latest");
            entity.Property(x => x.ConsentEventId).HasColumnName("ConsentEventID");
            entity.Property(x => x.ConsultationRequestId).HasColumnName("ConsultationRequestID");
            entity.Property(x => x.PersonalUserId).HasColumnName("PersonalUserID");
            entity.Property(x => x.ConsentDecision).HasMaxLength(10);
            entity.Property(x => x.ChangedByUserId).HasColumnName("ChangedByUserID");
            entity.Property(x => x.ChangedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_ConsultationRequestConsentHistory_ChangedAt");
            // EF maps request navigation by the non-null request ID. SQL Server additionally enforces beneficiary equality through the real composite FK; the nullable beneficiary column cannot be an EF principal key.
              entity.HasOne(x => x.Request).WithMany(x => x.ConsentHistory).HasForeignKey(x => x.ConsultationRequestId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_ConsultationRequestConsentHistory_ChangedBy");
        });

        modelBuilder.Entity<FamilyConnection>(entity =>
        {
            entity.ToTable("FamilyConnections", table =>
            {
                table.HasCheckConstraint("CK_FamilyConnections_ActiveStatus", "([ConnectionStatus] IN (N'Pending', N'Accepted') AND [IsActive] = 1) OR ([ConnectionStatus] IN (N'Rejected', N'Cancelled', N'Revoked') AND [IsActive] = 0)");
                table.HasCheckConstraint("CK_FamilyConnections_ResponseHistory", "([ConnectionStatus] = N'Pending' AND [RespondedByUserID] IS NULL AND [RespondedAt] IS NULL AND [EndedByUserID] IS NULL AND [EndedAt] IS NULL) OR ([ConnectionStatus] = N'Accepted' AND [RespondedByUserID] IS NOT NULL AND [RespondedAt] IS NOT NULL AND [EndedByUserID] IS NULL AND [EndedAt] IS NULL AND [RespondedAt] >= [RequestedAt]) OR ([ConnectionStatus] = N'Rejected' AND [RespondedByUserID] IS NOT NULL AND [RespondedAt] IS NOT NULL AND [EndedByUserID] IS NULL AND [EndedAt] IS NULL AND [RespondedAt] >= [RequestedAt]) OR ([ConnectionStatus] = N'Cancelled' AND [RespondedByUserID] IS NULL AND [RespondedAt] IS NULL AND [EndedByUserID] IS NOT NULL AND [EndedAt] IS NOT NULL AND [EndedAt] >= [RequestedAt]) OR ([ConnectionStatus] = N'Revoked' AND [RespondedByUserID] IS NOT NULL AND [RespondedAt] IS NOT NULL AND [EndedByUserID] IS NOT NULL AND [EndedAt] IS NOT NULL AND [RespondedAt] >= [RequestedAt] AND [EndedAt] >= [RequestedAt])");
                table.HasCheckConstraint("CK_FamilyConnections_Actors", "[RequestedByUserID] IN ([FamilyUserID], [PersonalUserID]) AND ([RespondedByUserID] IS NULL OR ([RespondedByUserID] IN ([FamilyUserID], [PersonalUserID]) AND [RespondedByUserID] <> [RequestedByUserID])) AND ([EndedByUserID] IS NULL OR [EndedByUserID] IN ([FamilyUserID], [PersonalUserID]))");
            });
            entity.HasAlternateKey(x => new { x.ConnectionId, x.PersonalUserId }).HasName("UQ_FamilyConnections_Connection_Personal");
            entity.HasAlternateKey(x => new { x.ConnectionId, x.FamilyUserId, x.PersonalUserId }).HasName("UQ_FamilyConnections_Connection_Participants");
            entity.HasIndex(x => new { x.FamilyUserId, x.PersonalUserId }).IsUnique().HasFilter("([IsActive]=(1))").HasDatabaseName("UX_FamilyConnections_OneActivePair");
            entity.HasIndex(x => new { x.RequestedByUserId, x.RequestedAt }).HasDatabaseName("IX_FamilyConnections_Requester_RequestedAt");
            entity.HasIndex(x => new { x.FamilyUserId, x.PersonalUserId, x.ConnectionStatus, x.RespondedAt }).IsDescending(false, false, false, true).HasDatabaseName("IX_FamilyConnections_RejectionCooldown");
            entity.Property(x => x.RequestedByUserId).HasColumnName("RequestedByUserID");
            entity.Property(x => x.RespondedByUserId).HasColumnName("RespondedByUserID");
            entity.Property(x => x.EndedByUserId).HasColumnName("EndedByUserID");
            entity.Property(x => x.EndedAt).HasColumnName("EndedAt");
            entity.Property(x => x.IsActive).HasDefaultValue(true, "DF_FamilyConnections_IsActive");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.RequestedByUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilyConnections_RequestedBy");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.RespondedByUserId).HasConstraintName("FK_FamilyConnections_RespondedBy");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.EndedByUserId).HasConstraintName("FK_FamilyConnections_EndedBy");
        });

        modelBuilder.Entity<ConsultationRequest>(entity =>
        {
            entity.ToTable("ConsultationRequests", table =>
            {
                table.HasCheckConstraint("CK_ConsultationRequests_RequestScenario", "([FamilyConnectionID] IS NULL AND [FamilyPermissionEventID] IS NULL AND ([PersonalUserID] IS NULL OR [PersonalUserID] = [RequesterUserID])) OR ([FamilyConnectionID] IS NOT NULL AND [FamilyPermissionEventID] IS NOT NULL AND [PersonalUserID] IS NOT NULL AND [PersonalUserID] <> [RequesterUserID])");
                table.HasCheckConstraint("CK_ConsultationRequests_RequesterNotTherapist", "[RequesterUserID] <> [TherapistUserID] AND ([PersonalUserID] IS NULL OR [PersonalUserID] <> [TherapistUserID])");
                table.HasCheckConstraint("CK_ConsultationRequests_PreferredFormat", "[PreferredFormat] IS NULL OR [PreferredFormat] IN (N'Online', N'In person')");
            });
            entity.Property(x => x.RequesterUserId).HasColumnName("RequesterUserID");
            entity.Property(x => x.FamilyConnectionId).HasColumnName("FamilyConnectionID");
            entity.Property(x => x.FamilyPermissionEventId).HasColumnName("FamilyPermissionEventID");
            entity.Property(x => x.PreferredFormat).HasMaxLength(20);
            entity.HasIndex(x => new { x.FamilyConnectionId, x.RequesterUserId, x.PersonalUserId }).HasDatabaseName("IX_ConsultationRequests_FamilyParticipants");
            entity.HasIndex(x => new { x.FamilyPermissionEventId, x.FamilyConnectionId }).HasDatabaseName("IX_ConsultationRequests_FamilyPermissionEvent");
            entity.HasIndex(x => new { x.RequesterUserId, x.CreatedAt }).IsDescending(false, true).HasDatabaseName("IX_ConsultationRequests_Requester_CreatedAt");
            entity.HasIndex(x => new { x.ConsultationRequestId, x.PersonalUserId }).IsUnique().HasDatabaseName("UQ_ConsultationRequests_Request_Beneficiary");
            entity.HasOne(x => x.RequesterUser).WithMany().HasForeignKey(x => x.RequesterUserId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_ConsultationRequests_Requester");
            entity.HasOne<FamilyConnection>().WithMany().HasPrincipalKey(x => new { x.ConnectionId, x.FamilyUserId, x.PersonalUserId }).HasForeignKey(x => new { x.FamilyConnectionId, x.RequesterUserId, x.PersonalUserId }).HasConstraintName("FK_ConsultationRequests_FamilyParticipants");
            entity.HasOne<FamilyConnectionPermissionHistory>().WithMany().HasPrincipalKey(x => new { x.PermissionEventId, x.ConnectionId }).HasForeignKey(x => new { x.FamilyPermissionEventId, x.FamilyConnectionId }).HasConstraintName("FK_ConsultationRequests_FamilyPermissionEvent");
        });

        modelBuilder.Entity<FamilySharingConsentHistory>(entity =>
        {
            entity.HasOne<FamilyConnection>().WithMany().HasPrincipalKey(x => new { x.ConnectionId, x.PersonalUserId }).HasForeignKey(x => new { x.ConnectionId, x.ChangedByUserId }).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_FamilySharingConsentHistory_PersonalOwner");
        });
    }
}




