using System;
using System.Collections.Generic;

namespace Nafas.Models;

public partial class User
{
    public int UserId { get; set; }

    public int RoleId { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string AccountStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<AccountStatusHistory> AccountStatusHistoryChangedByAdminUsers { get; set; } = new List<AccountStatusHistory>();

    public virtual ICollection<AccountStatusHistory> AccountStatusHistoryUsers { get; set; } = new List<AccountStatusHistory>();

    public virtual ICollection<ActivityEntry> ActivityEntries { get; set; } = new List<ActivityEntry>();

    public virtual ICollection<AdminPermissionAssignment> AdminPermissionAssignmentAdminUsers { get; set; } = new List<AdminPermissionAssignment>();

    public virtual ICollection<AdminPermissionAssignment> AdminPermissionAssignmentGrantedByAdminUsers { get; set; } = new List<AdminPermissionAssignment>();

    public virtual ICollection<AdminPermissionAssignment> AdminPermissionAssignmentRevokedByAdminUsers { get; set; } = new List<AdminPermissionAssignment>();

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual ICollection<ChatSession> ChatSessions { get; set; } = new List<ChatSession>();

    public virtual ICollection<ConsultationRequest> ConsultationRequestPersonalUsers { get; set; } = new List<ConsultationRequest>();

    public virtual ICollection<ConsultationRequest> ConsultationRequestTherapistUsers { get; set; } = new List<ConsultationRequest>();

    public virtual ICollection<FamilyConnection> FamilyConnectionFamilyUsers { get; set; } = new List<FamilyConnection>();

    public virtual ICollection<FamilyConnection> FamilyConnectionPersonalUsers { get; set; } = new List<FamilyConnection>();

    public virtual ICollection<FamilySharingConsentHistory> FamilySharingConsentHistories { get; set; } = new List<FamilySharingConsentHistory>();

    public virtual ICollection<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();

    public virtual ICollection<MoodEntry> MoodEntries { get; set; } = new List<MoodEntry>();

    public virtual Role Role { get; set; } = null!;

    public virtual ICollection<SupportGroupMembership> SupportGroupMemberships { get; set; } = new List<SupportGroupMembership>();

    public virtual ICollection<SupportGroupMessage> SupportGroupMessages { get; set; } = new List<SupportGroupMessage>();

    public virtual ICollection<SupportGroup> SupportGroups { get; set; } = new List<SupportGroup>();

    public virtual ICollection<TherapistApplicationStatusHistory> TherapistApplicationStatusHistories { get; set; } = new List<TherapistApplicationStatusHistory>();

    public virtual ICollection<TherapistApplication> TherapistApplications { get; set; } = new List<TherapistApplication>();

    public virtual TherapistProfile? TherapistProfile { get; set; }

    public virtual UserProfile? UserProfile { get; set; }
}
