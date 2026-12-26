using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Nafas.Models;

namespace Nafas.Data;

public partial class NafasDbContext : DbContext
{
    public NafasDbContext(DbContextOptions<NafasDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AccountStatusHistory> AccountStatusHistories { get; set; }

    public virtual DbSet<ActivityEntry> ActivityEntries { get; set; }

    public virtual DbSet<AdminPermission> AdminPermissions { get; set; }

    public virtual DbSet<AdminPermissionAssignment> AdminPermissionAssignments { get; set; }

    public virtual DbSet<AdminRolePermission> AdminRolePermissions { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<ChatMessage> ChatMessages { get; set; }

    public virtual DbSet<ChatSession> ChatSessions { get; set; }

    public virtual DbSet<ConsultationRequest> ConsultationRequests { get; set; }

    public virtual DbSet<FamilyConnection> FamilyConnections { get; set; }

    public virtual DbSet<FamilySharingConsentHistory> FamilySharingConsentHistories { get; set; }

    public virtual DbSet<JournalEntry> JournalEntries { get; set; }

    public virtual DbSet<MoodEntry> MoodEntries { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<SharingCategory> SharingCategories { get; set; }

    public virtual DbSet<SupportGroup> SupportGroups { get; set; }

    public virtual DbSet<SupportGroupMembership> SupportGroupMemberships { get; set; }

    public virtual DbSet<SupportGroupMessage> SupportGroupMessages { get; set; }

    public virtual DbSet<TherapistApplication> TherapistApplications { get; set; }

    public virtual DbSet<TherapistApplicationStatusHistory> TherapistApplicationStatusHistories { get; set; }

    public virtual DbSet<TherapistCredential> TherapistCredentials { get; set; }

    public virtual DbSet<TherapistProfile> TherapistProfiles { get; set; }

    public virtual DbSet<TherapistSession> TherapistSessions { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserProfile> UserProfiles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccountStatusHistory>(entity =>
        {
            entity.ToTable("AccountStatusHistory", tb =>
            {
                tb.HasTrigger("TR_AccountStatusHistory_ApplyToUsers");
                tb.UseSqlOutputClause(false);
            });

            entity.HasIndex(e => new { e.UserId, e.ChangedAt, e.AccountStatusHistoryId }, "IX_AccountStatusHistory_User_ChangedAt").IsDescending(false, true, true);

            entity.Property(e => e.AccountStatusHistoryId).HasColumnName("AccountStatusHistoryID");
            entity.Property(e => e.ChangedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_AccountStatusHistory_ChangedAt");
            entity.Property(e => e.ChangedByAdminUserId).HasColumnName("ChangedByAdminUserID");
            entity.Property(e => e.NewStatus).HasMaxLength(20);
            entity.Property(e => e.OldStatus).HasMaxLength(20);
            entity.Property(e => e.Reason).HasMaxLength(1000);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.ChangedByAdminUser).WithMany(p => p.AccountStatusHistoryChangedByAdminUsers)
                .HasForeignKey(d => d.ChangedByAdminUserId)
                .HasConstraintName("FK_AccountStatusHistory_AdminUsers");

            entity.HasOne(d => d.User).WithMany(p => p.AccountStatusHistoryUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AccountStatusHistory_Users");
        });

        modelBuilder.Entity<ActivityEntry>(entity =>
        {
            entity.Property(e => e.ActivityEntryId).HasColumnName("ActivityEntryID");
            entity.Property(e => e.ActivityName).HasMaxLength(150);
            entity.Property(e => e.RecordedAt).HasDefaultValueSql("(sysdatetime())", "DF_ActivityEntries_RecordedAt");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.ActivityEntries)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ActivityEntries_Users");
        });

        modelBuilder.Entity<AdminPermission>(entity =>
        {
            entity.HasKey(e => e.PermissionId);

            entity.HasIndex(e => e.PermissionCode, "UQ_AdminPermissions_PermissionCode").IsUnique();

            entity.Property(e => e.PermissionId).HasColumnName("PermissionID");
            entity.Property(e => e.Description).HasMaxLength(300);
            entity.Property(e => e.PermissionCode).HasMaxLength(100);
        });

        modelBuilder.Entity<AdminPermissionAssignment>(entity =>
        {
            entity.HasKey(e => e.PermissionAssignmentId);

            entity.ToTable(tb =>
            {
                tb.HasTrigger("TR_AdminPermissionAssignments_ValidateAdmins");
                tb.UseSqlOutputClause(false);
            });

            entity.HasIndex(e => new { e.AdminUserId, e.PermissionId, e.RevokedAt }, "IX_AdminPermissionAssignments_Admin_Permission");

            entity.HasIndex(e => new { e.AdminUserId, e.PermissionId }, "UX_AdminPermissionAssignments_OneActiveGrant")
                .IsUnique()
                .HasFilter("([RevokedAt] IS NULL)");

            entity.Property(e => e.PermissionAssignmentId).HasColumnName("PermissionAssignmentID");
            entity.Property(e => e.AdminUserId).HasColumnName("AdminUserID");
            entity.Property(e => e.GrantedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_AdminPermissionAssignments_GrantedAt");
            entity.Property(e => e.GrantedByAdminUserId).HasColumnName("GrantedByAdminUserID");
            entity.Property(e => e.PermissionId).HasColumnName("PermissionID");
            entity.Property(e => e.Reason).HasMaxLength(500);
            entity.Property(e => e.RevokedByAdminUserId).HasColumnName("RevokedByAdminUserID");

            entity.HasOne(d => d.AdminUser).WithMany(p => p.AdminPermissionAssignmentAdminUsers)
                .HasForeignKey(d => d.AdminUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AdminPermissionAssignments_AdminUsers");

            entity.HasOne(d => d.GrantedByAdminUser).WithMany(p => p.AdminPermissionAssignmentGrantedByAdminUsers)
                .HasForeignKey(d => d.GrantedByAdminUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AdminPermissionAssignments_GrantedBy");

            entity.HasOne(d => d.Permission).WithMany(p => p.AdminPermissionAssignments)
                .HasForeignKey(d => d.PermissionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AdminPermissionAssignments_Permissions");

            entity.HasOne(d => d.RevokedByAdminUser).WithMany(p => p.AdminPermissionAssignmentRevokedByAdminUsers)
                .HasForeignKey(d => d.RevokedByAdminUserId)
                .HasConstraintName("FK_AdminPermissionAssignments_RevokedBy");
        });

        modelBuilder.Entity<AdminRolePermission>(entity =>
        {
            entity.HasKey(e => new { e.RoleId, e.PermissionId });

            entity.ToTable(tb =>
            {
                tb.HasTrigger("TR_AdminRolePermissions_ValidateGrant");
                tb.UseSqlOutputClause(false);
            });

            entity.HasIndex(e => new { e.PermissionId, e.RoleId }, "IX_AdminRolePermissions_PermissionID");

            entity.Property(e => e.RoleId).HasColumnName("RoleID");
            entity.Property(e => e.PermissionId).HasColumnName("PermissionID");
            entity.Property(e => e.GrantedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_AdminRolePermissions_GrantedAt");

            entity.HasOne(d => d.Permission).WithMany(p => p.AdminRolePermissions)
                .HasForeignKey(d => d.PermissionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AdminRolePermissions_Permissions");

            entity.HasOne(d => d.Role).WithMany(p => p.AdminRolePermissions)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AdminRolePermissions_Roles");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(e => new { e.ActorUserId, e.OccurredAt }, "IX_AuditLogs_Actor_OccurredAt");

            entity.HasIndex(e => e.OccurredAt, "IX_AuditLogs_OccurredAt");

            entity.Property(e => e.AuditLogId).HasColumnName("AuditLogID");
            entity.Property(e => e.ActionCode).HasMaxLength(100);
            entity.Property(e => e.ActorUserId).HasColumnName("ActorUserID");
            entity.Property(e => e.EntityId)
                .HasMaxLength(100)
                .HasColumnName("EntityID");
            entity.Property(e => e.EntityType).HasMaxLength(80);
            entity.Property(e => e.OccurredAt).HasDefaultValueSql("(sysutcdatetime())", "DF_AuditLogs_OccurredAt");
            entity.Property(e => e.Reason).HasMaxLength(1000);

            entity.HasOne(d => d.ActorUser).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.ActorUserId)
                .HasConstraintName("FK_AuditLogs_Users");
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasIndex(e => new { e.ChatSessionId, e.SentAt }, "IX_ChatMessages_Session_SentAt");

            entity.Property(e => e.ChatMessageId).HasColumnName("ChatMessageID");
            entity.Property(e => e.ChatSessionId).HasColumnName("ChatSessionID");
            entity.Property(e => e.SenderType).HasMaxLength(10);
            entity.Property(e => e.SentAt).HasDefaultValueSql("(sysdatetime())", "DF_ChatMessages_SentAt");

            entity.HasOne(d => d.ChatSession).WithMany(p => p.ChatMessages)
                .HasForeignKey(d => d.ChatSessionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChatMessages_ChatSessions");
        });

        modelBuilder.Entity<ChatSession>(entity =>
        {
            entity.HasIndex(e => new { e.PersonalUserId, e.CreatedAt }, "IX_ChatSessions_PersonalUser_CreatedAt");

            entity.Property(e => e.ChatSessionId).HasColumnName("ChatSessionID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())", "DF_ChatSessions_CreatedAt");
            entity.Property(e => e.PersonalUserId).HasColumnName("PersonalUserID");

            entity.HasOne(d => d.PersonalUser).WithMany(p => p.ChatSessions)
                .HasForeignKey(d => d.PersonalUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChatSessions_Users");
        });

        modelBuilder.Entity<ConsultationRequest>(entity =>
        {
            entity.Property(e => e.ConsultationRequestId).HasColumnName("ConsultationRequestID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())", "DF_ConsultationRequests_CreatedAt");
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.PersonalUserId).HasColumnName("PersonalUserID");
            entity.Property(e => e.RequestStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Pending", "DF_ConsultationRequests_RequestStatus");
            entity.Property(e => e.TherapistUserId).HasColumnName("TherapistUserID");
            entity.Property(e => e.Topic).HasMaxLength(120);
            entity.Property(e => e.PreferredDateTime).HasPrecision(0);

            entity.HasOne(d => d.PersonalUser).WithMany(p => p.ConsultationRequestPersonalUsers)
                .HasForeignKey(d => d.PersonalUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ConsultationRequests_PersonalUser");

            entity.HasOne(d => d.TherapistUser).WithMany(p => p.ConsultationRequestTherapistUsers)
                .HasForeignKey(d => d.TherapistUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ConsultationRequests_TherapistUser");
        });

        modelBuilder.Entity<FamilyConnection>(entity =>
        {
            entity.HasKey(e => e.ConnectionId);

            entity.Property(e => e.ConnectionId).HasColumnName("ConnectionID");
            entity.Property(e => e.ConnectionStatus).HasMaxLength(20);
            entity.Property(e => e.FamilyUserId).HasColumnName("FamilyUserID");
            entity.Property(e => e.PersonalUserId).HasColumnName("PersonalUserID");
            entity.Property(e => e.RequestedAt).HasDefaultValueSql("(sysdatetime())", "DF_FamilyConnections_RequestedAt");

            entity.HasOne(d => d.FamilyUser).WithMany(p => p.FamilyConnectionFamilyUsers)
                .HasForeignKey(d => d.FamilyUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FamilyConnections_FamilyUser");

            entity.HasOne(d => d.PersonalUser).WithMany(p => p.FamilyConnectionPersonalUsers)
                .HasForeignKey(d => d.PersonalUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FamilyConnections_PersonalUser");
        });

        modelBuilder.Entity<FamilySharingConsentHistory>(entity =>
        {
            entity.HasKey(e => e.ConsentEventId);

            entity.ToTable("FamilySharingConsentHistory");

            entity.Property(e => e.ConsentEventId).HasColumnName("ConsentEventID");
            entity.Property(e => e.ChangedAt).HasDefaultValueSql("(sysdatetime())", "DF_FamilySharingConsentHistory_ChangedAt");
            entity.Property(e => e.ChangedByUserId).HasColumnName("ChangedByUserID");
            entity.Property(e => e.ConnectionId).HasColumnName("ConnectionID");
            entity.Property(e => e.ConsentAction).HasMaxLength(10);
            entity.Property(e => e.SharingCategoryId).HasColumnName("SharingCategoryID");

            entity.HasOne(d => d.ChangedByUser).WithMany(p => p.FamilySharingConsentHistories)
                .HasForeignKey(d => d.ChangedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FamilySharingConsentHistory_Users");

            entity.HasOne(d => d.Connection).WithMany(p => p.FamilySharingConsentHistories)
                .HasForeignKey(d => d.ConnectionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FamilySharingConsentHistory_Connections");

            entity.HasOne(d => d.SharingCategory).WithMany(p => p.FamilySharingConsentHistories)
                .HasForeignKey(d => d.SharingCategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FamilySharingConsentHistory_Categories");
        });

        modelBuilder.Entity<JournalEntry>(entity =>
        {
            entity.Property(e => e.JournalEntryId).HasColumnName("JournalEntryID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())", "DF_JournalEntries_CreatedAt");
            entity.Property(e => e.Title).HasMaxLength(150);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.JournalEntries)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JournalEntries_Users");
        });

        modelBuilder.Entity<MoodEntry>(entity =>
        {
            entity.Property(e => e.MoodEntryId).HasColumnName("MoodEntryID");
            entity.Property(e => e.MoodValue).HasMaxLength(10);
            entity.Property(e => e.RecordedAt).HasDefaultValueSql("(sysdatetime())", "DF_MoodEntries_RecordedAt");
            entity.Property(e => e.Reflection).HasMaxLength(1000);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.MoodEntries)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MoodEntries_Users");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasIndex(e => e.RoleName, "UQ_Roles_RoleName").IsUnique();

            entity.Property(e => e.RoleId).HasColumnName("RoleID");
            entity.Property(e => e.RoleName).HasMaxLength(30);
        });

        modelBuilder.Entity<SharingCategory>(entity =>
        {
            entity.HasIndex(e => e.CategoryName, "UQ_SharingCategories_CategoryName").IsUnique();

            entity.Property(e => e.SharingCategoryId).HasColumnName("SharingCategoryID");
            entity.Property(e => e.CategoryName).HasMaxLength(40);
        });

        modelBuilder.Entity<SupportGroup>(entity =>
        {
            entity.HasIndex(e => e.LeaderTherapistId, "IX_SupportGroups_Leader");

            entity.HasIndex(e => e.GroupStatus, "IX_SupportGroups_Status");

            entity.Property(e => e.SupportGroupId).HasColumnName("SupportGroupID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())", "DF_SupportGroups_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.GroupName).HasMaxLength(120);
            entity.Property(e => e.GroupStatus)
                .HasMaxLength(10)
                .HasDefaultValue("Active", "DF_SupportGroups_GroupStatus");
            entity.Property(e => e.LeaderTherapistId).HasColumnName("LeaderTherapistID");

            entity.HasOne(d => d.LeaderTherapist).WithMany(p => p.SupportGroups)
                .HasForeignKey(d => d.LeaderTherapistId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SupportGroups_LeaderUser");
        });

        modelBuilder.Entity<SupportGroupMembership>(entity =>
        {
            entity.HasKey(e => e.MembershipId);

            entity.HasIndex(e => new { e.SupportGroupId, e.PersonalUserId, e.MembershipStartAt, e.MembershipEndAt }, "IX_SupportGroupMemberships_Group_User_Period");

            entity.HasIndex(e => new { e.SupportGroupId, e.PersonalUserId }, "UX_SupportGroupMemberships_Active_Group_User")
                .IsUnique()
                .HasFilter("([MembershipEndAt] IS NULL)");

            entity.Property(e => e.MembershipId).HasColumnName("MembershipID");
            entity.Property(e => e.MembershipStartAt).HasDefaultValueSql("(sysdatetime())", "DF_SupportGroupMemberships_StartAt");
            entity.Property(e => e.PersonalUserId).HasColumnName("PersonalUserID");
            entity.Property(e => e.SupportGroupId).HasColumnName("SupportGroupID");

            entity.HasOne(d => d.PersonalUser).WithMany(p => p.SupportGroupMemberships)
                .HasForeignKey(d => d.PersonalUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SupportGroupMemberships_Users");

            entity.HasOne(d => d.SupportGroup).WithMany(p => p.SupportGroupMemberships)
                .HasForeignKey(d => d.SupportGroupId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SupportGroupMemberships_Groups");
        });

        modelBuilder.Entity<SupportGroupMessage>(entity =>
        {
            entity.HasIndex(e => new { e.SupportGroupId, e.SentAt }, "IX_SupportGroupMessages_Group_SentAt");

            entity.HasIndex(e => new { e.TherapistLeaderUserId, e.SentAt }, "IX_SupportGroupMessages_Leader_SentAt");

            entity.HasIndex(e => new { e.MembershipId, e.SentAt }, "IX_SupportGroupMessages_Membership_SentAt");

            entity.Property(e => e.SupportGroupMessageId).HasColumnName("SupportGroupMessageID");
            entity.Property(e => e.MembershipId).HasColumnName("MembershipID");
            entity.Property(e => e.SentAt).HasDefaultValueSql("(sysdatetime())", "DF_SupportGroupMessages_SentAt");
            entity.Property(e => e.SupportGroupId).HasColumnName("SupportGroupID");
            entity.Property(e => e.TherapistLeaderUserId).HasColumnName("TherapistLeaderUserID");

            entity.HasOne(d => d.Membership).WithMany(p => p.SupportGroupMessages)
                .HasForeignKey(d => d.MembershipId)
                .HasConstraintName("FK_SupportGroupMessages_Memberships");

            entity.HasOne(d => d.SupportGroup).WithMany(p => p.SupportGroupMessages)
                .HasForeignKey(d => d.SupportGroupId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SupportGroupMessages_Groups");

            entity.HasOne(d => d.TherapistLeaderUser).WithMany(p => p.SupportGroupMessages)
                .HasForeignKey(d => d.TherapistLeaderUserId)
                .HasConstraintName("FK_SupportGroupMessages_LeaderUsers");
        });

        modelBuilder.Entity<TherapistApplication>(entity =>
        {
            entity.HasKey(e => e.ApplicationId);

            entity.ToTable(tb =>
            {
                tb.HasTrigger("TR_TherapistApplications_InsertPendingStatus");
                tb.UseSqlOutputClause(false);
            });

            entity.HasIndex(e => new { e.TherapistUserId, e.ApplicationNumber }, "UQ_TherapistApplications_User_ApplicationNumber").IsUnique();

            entity.Property(e => e.ApplicationId).HasColumnName("ApplicationID");
            entity.Property(e => e.Biography).HasMaxLength(3000);
            entity.Property(e => e.ClinicLocation).HasMaxLength(300);
            entity.Property(e => e.ConsultationFormats).HasMaxLength(200);
            entity.Property(e => e.ExperienceSummary).HasMaxLength(1500);
            entity.Property(e => e.Languages).HasMaxLength(300);
            entity.Property(e => e.ProfessionalTitle).HasMaxLength(100);
            entity.Property(e => e.Specialization).HasMaxLength(120);
            entity.Property(e => e.SubmittedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_TherapistApplications_SubmittedAt");
            entity.Property(e => e.TherapistUserId).HasColumnName("TherapistUserID");

            entity.HasOne(d => d.TherapistUser).WithMany(p => p.TherapistApplications)
                .HasForeignKey(d => d.TherapistUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TherapistApplications_Users");
        });

        modelBuilder.Entity<TherapistApplicationStatusHistory>(entity =>
        {
            entity.HasKey(e => e.ApplicationStatusHistoryId);

            entity.ToTable("TherapistApplicationStatusHistory", tb =>
            {
                tb.HasTrigger("TR_TherapistApplicationStatusHistory_AdminReviewer");
                tb.UseSqlOutputClause(false);
            });

            entity.HasIndex(e => new { e.ApplicationId, e.ChangedAt, e.ApplicationStatusHistoryId }, "IX_TherapistApplicationStatusHistory_Application_ChangedAt").IsDescending(false, true, true);

            entity.Property(e => e.ApplicationStatusHistoryId).HasColumnName("ApplicationStatusHistoryID");
            entity.Property(e => e.ApplicationId).HasColumnName("ApplicationID");
            entity.Property(e => e.ApplicationStatus).HasMaxLength(20);
            entity.Property(e => e.ChangedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_TherapistApplicationStatusHistory_ChangedAt");
            entity.Property(e => e.ChangedByAdminUserId).HasColumnName("ChangedByAdminUserID");
            entity.Property(e => e.ReviewNotes).HasMaxLength(1000);

            entity.HasOne(d => d.Application).WithMany(p => p.TherapistApplicationStatusHistories)
                .HasForeignKey(d => d.ApplicationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TherapistApplicationStatusHistory_Applications");

            entity.HasOne(d => d.ChangedByAdminUser).WithMany(p => p.TherapistApplicationStatusHistories)
                .HasForeignKey(d => d.ChangedByAdminUserId)
                .HasConstraintName("FK_TherapistApplicationStatusHistory_AdminUsers");
        });

        modelBuilder.Entity<TherapistCredential>(entity =>
        {
            entity.HasKey(e => e.CredentialId);

            entity.HasIndex(e => new { e.ApplicationId, e.CredentialType }, "IX_TherapistCredentials_Application_Type");

            entity.Property(e => e.CredentialId).HasColumnName("CredentialID");
            entity.Property(e => e.ApplicationId).HasColumnName("ApplicationID");
            entity.Property(e => e.ContentType).HasMaxLength(100);
            entity.Property(e => e.CredentialName).HasMaxLength(200);
            entity.Property(e => e.CredentialReference).HasMaxLength(100);
            entity.Property(e => e.CredentialType).HasMaxLength(30);
            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.FileReference).HasMaxLength(500);
            entity.Property(e => e.IssuingOrganization).HasMaxLength(200);
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_TherapistCredentials_UploadedAt");

            entity.HasOne(d => d.Application).WithMany(p => p.TherapistCredentials)
                .HasForeignKey(d => d.ApplicationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TherapistCredentials_Applications");
        });

        modelBuilder.Entity<TherapistProfile>(entity =>
        {
            entity.HasKey(e => e.TherapistUserId);

            entity.Property(e => e.TherapistUserId)
                .ValueGeneratedNever()
                .HasColumnName("TherapistUserID");
            entity.Property(e => e.AvailabilityStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Unavailable", "DF_TherapistProfiles_AvailabilityStatus");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_TherapistProfiles_CreatedAt");

            entity.HasOne(d => d.TherapistUser).WithOne(p => p.TherapistProfile)
                .HasForeignKey<TherapistProfile>(d => d.TherapistUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TherapistProfiles_Users");
        });

        modelBuilder.Entity<TherapistSession>(entity =>
        {
            entity.HasIndex(e => new { e.ConsultationRequestId, e.SessionStartAt }, "IX_TherapistSessions_Request_Start");

            entity.HasIndex(e => new { e.SessionStartAt, e.SessionStatus }, "IX_TherapistSessions_Start_Status");

            entity.Property(e => e.TherapistSessionId).HasColumnName("TherapistSessionID");
            entity.Property(e => e.ConsultationRequestId).HasColumnName("ConsultationRequestID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())", "DF_TherapistSessions_CreatedAt");
            entity.Property(e => e.SessionEndAt).HasPrecision(0);
            entity.Property(e => e.SessionStartAt).HasPrecision(0);
            entity.Property(e => e.SessionStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Scheduled", "DF_TherapistSessions_SessionStatus");

            entity.HasOne(d => d.ConsultationRequest).WithMany(p => p.TherapistSessions)
                .HasForeignKey(d => d.ConsultationRequestId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TherapistSessions_ConsultationRequests");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable(tb =>
            {
                tb.HasTrigger("TR_Users_RequireAccountStatusHistory");
                tb.UseSqlOutputClause(false);
            });

            entity.HasIndex(e => e.Email, "UQ_Users_Email").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.AccountStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Active", "DF_Users_AccountStatus");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Users_CreatedAt");
            entity.Property(e => e.DisplayName).HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(254);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.RoleId).HasColumnName("RoleID");

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Users_Roles");
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(e => e.UserId);

            entity.Property(e => e.UserId)
                .ValueGeneratedNever()
                .HasColumnName("UserID");
            entity.Property(e => e.OnboardingCompletedAt)
                .HasColumnType("datetime2(7)")
                .HasColumnName("OnboardingCompletedAt");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_UserProfiles_CreatedAt");
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.PreferredLanguage)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength()
                .HasDefaultValue("ar", "DF_UserProfiles_PreferredLanguage");
            entity.Property(e => e.ProfilePhotoFileReference).HasMaxLength(500);
            entity.Property(e => e.Pronouns).HasMaxLength(40);

            entity.HasOne(d => d.User).WithOne(p => p.UserProfile)
                .HasForeignKey<UserProfile>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserProfiles_Users");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
