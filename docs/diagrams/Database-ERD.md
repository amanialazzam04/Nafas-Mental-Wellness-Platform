# Database-ERD

```mermaid
erDiagram
    AccountStatusHistory {
        int AccountStatusHistoryID PK
        int UserID
        nvarchar OldStatus
        nvarchar NewStatus
        nvarchar Reason
        int ChangedByAdminUserID
        datetime2 ChangedAt
    }
    ActivityEntries {
        int ActivityEntryID PK
        int UserID
        nvarchar ActivityName
        date ActivityDate
        bit IsCompleted
        datetime2 CompletedAt
        datetime2 RecordedAt
    }
    AdminPermissionAssignments {
        bigint PermissionAssignmentID PK
        int AdminUserID
        int PermissionID
        int GrantedByAdminUserID
        datetime2 GrantedAt
        int RevokedByAdminUserID
        datetime2 RevokedAt
        nvarchar Reason
    }
    AdminPermissions {
        int PermissionID PK
        nvarchar PermissionCode
        nvarchar Description
    }
    AdminRolePermissions {
        int RoleID PK
        int PermissionID PK
        datetime2 GrantedAt
    }
    AiProcessingConsentEvents {
        bigint EventId PK
        int UserId
        varchar FeatureCode
        varchar ScopeVersion
        tinyint Decision
        datetime2 ChangedAtUtc
        datetime2 DetachedAtUtc
    }
    AiRequests {
        uniqueidentifier RequestId PK
        int UserId
        uniqueidentifier ClientRequestId
        varchar FeatureCode
        bigint ConsentEventId
        varchar ConsentScopeVersion
        tinyint ConsentDecision
        int ChatSessionId
        int JournalEntryId
        varchar State
        varchar ResultCode
        datetime2 CreatedAtUtc
        datetime2 ExpiresAtUtc
        datetime2 CompletedAtUtc
        datetime2 CancelRequestedAtUtc
        timestamp RowVersion
    }
    AppointmentDecisionHistory {
        bigint DecisionID PK
        bigint ProposalID
        int ActorUserID
        nvarchar Decision
        datetime2 ChangedAt
    }
    AppointmentProposals {
        bigint ProposalID PK
        int ConsultationRequestID
        int TherapistUserID
        datetimeoffset StartsAt
        datetimeoffset EndsAt
        datetime2 CreatedAt
        int ReplacesSessionID
    }
    AuditLogs {
        bigint AuditLogID PK
        int ActorUserID
        nvarchar ActionCode
        nvarchar EntityType
        nvarchar EntityID
        nvarchar Reason
        datetime2 OccurredAt
    }
    CareRelationshipAgreementHistory {
        bigint AgreementEventID PK
        int SourceConsultationRequestID
        int PersonalUserID
        int TherapistUserID
        int ActorUserID
        nvarchar Decision
        nvarchar Reason
        datetime2 ChangedAt
    }
    ChatMessages {
        int ChatMessageID PK
        int ChatSessionID
        nvarchar SenderType
        nvarchar MessageContent
        datetime2 SentAt
    }
    ChatSessions {
        int ChatSessionID PK
        int PersonalUserID
        datetime2 CreatedAt
        datetime2 EndedAt
        nvarchar SupportMode
    }
    ClinicalNoteRevisions {
        bigint RevisionID PK
        int ClinicalNoteID
        int RevisionNumber
        nvarchar NoteText
        int AuthorTherapistUserID
        nvarchar Reason
        datetime2 CreatedAt
    }
    ClinicalNotes {
        int ClinicalNoteID PK
        int TherapistUserID
        int PersonalUserID
        int TherapistSessionID
        nvarchar NoteText
        datetime2 CreatedAt
        datetime2 UpdatedAt
        nvarchar Status
    }
    ConsultationRequestConsentHistory {
        bigint ConsentEventID PK
        int ConsultationRequestID
        int PersonalUserID
        nvarchar ConsentDecision
        int ChangedByUserID
        datetime2 ChangedAt
    }
    ConsultationRequests {
        int ConsultationRequestID PK
        int PersonalUserID
        int TherapistUserID
        nvarchar Topic
        nvarchar Message
        datetimeoffset PreferredDateTime
        nvarchar RequestStatus
        datetime2 CreatedAt
        datetime2 UpdatedAt
        int RequesterUserID
        int FamilyConnectionID
        int FamilyPermissionEventID
        nvarchar PreferredFormat
        int PriceReviewID
        decimal PriceAmountSnapshot
        char PriceCurrencySnapshot
        smallint DurationMinutesSnapshot
    }
    FamilyConnectionPermissionHistory {
        int PermissionEventID PK
        int ConnectionID
        nvarchar PermissionType
        nvarchar PermissionAction
        datetime2 ChangedAt
        int ChangedByUserID
    }
    FamilyConnections {
        int ConnectionID PK
        int FamilyUserID
        int PersonalUserID
        nvarchar ConnectionStatus
        datetime2 RequestedAt
        datetime2 RespondedAt
        int RequestedByUserID
        int RespondedByUserID
        int EndedByUserID
        datetime2 EndedAt
        bit IsActive
    }
    FamilyLearningProgress {
        int UserID PK
        tinyint ItemType PK
        nvarchar ItemKey PK
        datetime2 FirstViewedAtUtc
        datetime2 LastViewedAtUtc
        datetime2 CompletedAtUtc
        datetime2 BookmarkedAtUtc
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
        timestamp RowVersion
    }
    FamilyOnboardingGoals {
        int UserID PK
        nvarchar GoalCode PK
        datetime2 SelectedAt
    }
    FamilyOnboardingPreferences {
        int UserID PK
        nvarchar SupportingRole
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    FamilyPracticeAttempts {
        bigint AttemptID PK
        int UserID
        tinyint ItemType
        nvarchar ItemKey
        uniqueidentifier ClientRequestId
        tinyint Mode
        datetime2 StartedAtUtc
        datetime2 CompletedAtUtc
    }
    FamilySavedCareActivities {
        int UserID PK
        nvarchar ActivityKey PK
        datetime2 SavedAtUtc
        datetime2 CompletedAtUtc
        timestamp RowVersion
    }
    FamilySharingConsentHistory {
        int ConsentEventID PK
        int ConnectionID
        int SharingCategoryID
        nvarchar ConsentAction
        datetime2 ChangedAt
        int ChangedByUserID
    }
    FamilySupportMessages {
        bigint FamilySupportMessageID PK
        int ConnectionID
        int SenderUserID
        int RecipientUserID
        nvarchar MessageCode
        datetime2 SentAt
        datetime2 ReadAt
        datetime2 DismissedAt
        datetime2 AppreciatedAt
    }
    GroupParticipationStatusHistory {
        bigint StatusHistoryID PK
        int ParticipationID
        nvarchar PreviousStatus
        nvarchar NewStatus
        int ActorUserID
        nvarchar OperationCode
        nvarchar Reason
        datetime2 ChangedAt
    }
    GroupSessionLifecycleHistory {
        bigint LifecycleEventID PK
        int GroupSessionID
        int ActorUserID
        nvarchar Decision
        nvarchar Reason
        datetime2 ChangedAt
    }
    GroupSessionParticipation {
        int ParticipationID PK
        int GroupSessionID
        int PersonalUserID
        nvarchar Status
        nvarchar Nickname
        datetime2 RequestedAt
        int ReviewedByTherapistUserID
        datetime2 ReviewedAt
        int WaitlistPosition
        datetime2 PaymentDeadline
        datetime2 CreatedAt
    }
    GroupSessionReviewHistory {
        int ReviewID PK
        int GroupSessionID
        nvarchar Decision
        int ReviewedByAdminUserID
        nvarchar ReviewReason
        datetime2 ReviewedAt
    }
    GroupSessions {
        int GroupSessionID PK
        int TherapistUserID
        int SupportGroupID
        nvarchar Title
        nvarchar Description
        nvarchar Topic
        datetimeoffset StartsAt
        datetimeoffset EndsAt
        smallint Capacity
        decimal Price
        char Currency
        int PriceProposalID
        nvarchar PublicationStatus
        bit AudioOnly
        bit CameraRequired
        datetime2 CreatedAt
        nvarchar LifecycleStatus
    }
    JournalEntries {
        int JournalEntryID PK
        int UserID
        date EntryDate
        nvarchar Title
        nvarchar EntryText
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ManagedContent {
        bigint ContentID PK
        nvarchar ContentKey
        int Version
        nvarchar ContentType
        char LanguageCode
        nvarchar Title
        nvarchar Body
        nvarchar Status
        int CreatedByAdminUserID
        int UpdatedByAdminUserID
        datetime2 CreatedAt
        datetime2 UpdatedAt
        datetime2 PublishedAt
    }
    MediaAttendanceIntervals {
        bigint AttendanceIntervalId PK
        bigint MediaParticipantId
        varchar ProviderParticipantSid
        datetime2 JoinedAt
        datetime2 LeftAt
        varchar LeaveReason
        datetime2 CreatedAt
    }
    MediaModerationEvents {
        bigint MediaModerationEventId PK
        bigint MediaRoomId
        int ActorUserID
        bigint TargetParticipantId
        varchar Action
        datetime2 OccurredAt
        varchar Outcome
        uniqueidentifier OperationKey
    }
    MediaParticipants {
        bigint MediaParticipantId PK
        bigint MediaRoomId
        int UserID
        varchar ParticipantKey
        nvarchar DisplayAlias
        datetime2 CreatedAt
    }
    MediaRooms {
        bigint MediaRoomId PK
        int TherapistSessionID
        int GroupSessionID
        varchar RoomKey
        varchar State
        datetimeoffset OpensAt
        datetimeoffset StartsAt
        datetimeoffset EndsAt
        datetime2 StartedAt
        datetime2 EndedAt
        datetime2 CreatedAt
        bit IsCurrent
        timestamp RowVersion
    }
    MediaWebhookEvents {
        bigint MediaWebhookEventId PK
        varchar ProviderEventId
        bigint MediaRoomId
        varchar EventType
        datetime2 OccurredAt
        datetime2 ReceivedAt
        datetime2 ProcessedAt
        varchar ProcessingStatus
        bigint MediaParticipantId
        varchar ProviderParticipantSid
    }
    ModerationReports {
        bigint ModerationReportID PK
        int ReporterUserID
        nvarchar ReportedEntityType
        nvarchar ReportedEntityID
        nvarchar Reason
        nvarchar Status
        int ReviewedByAdminUserID
        nvarchar ReviewReason
        datetime2 CreatedAt
        datetime2 ReviewedAt
        bigint ReportedTherapistMessageID
        datetime2 DisclosureConfirmedAt
    }
    MoodEntries {
        int MoodEntryID PK
        int UserID
        nvarchar MoodValue
        nvarchar Reflection
        datetime2 RecordedAt
    }
    NotificationPreferences {
        int UserID PK
        nvarchar NotificationType PK
        bit IsEnabled
        datetime2 UpdatedAt
    }
    Notifications {
        bigint NotificationID PK
        int RecipientUserID
        nvarchar NotificationType
        nvarchar ResourceKey
        int ConnectionID
        int PermissionEventID
        bigint FamilySupportMessageID
        int ConsultationRequestID
        bigint SubscriptionID
        datetime2 CreatedAt
        datetime2 ReadAt
        datetime2 DismissedAt
        int FamilySharingConsentEventID
        int GroupSessionID
        int ParticipationID
        bigint SupportTicketID
        bigint ModerationReportID
        bigint SettlementID
        int SafetyAlertReviewID
    }
    Payments {
        bigint PaymentID PK
        int PayingUserID
        bigint SubscriptionID
        int ConsultationRequestID
        int GroupParticipationID
        decimal Amount
        char Currency
        nvarchar Status
        nvarchar ProviderReference
        datetime2 CreatedAt
        datetime2 VerifiedAt
    }
    PersonalOnboardingActivities {
        int UserID PK
        nvarchar ActivityCode PK
        datetime2 SelectedAt
    }
    PersonalOnboardingGoals {
        int UserID PK
        nvarchar GoalCode PK
        datetime2 SelectedAt
    }
    PersonalOnboardingInterests {
        int UserID PK
        nvarchar InterestCode PK
        datetime2 SelectedAt
    }
    PersonalOnboardingPreferences {
        int UserID PK
        nvarchar SupportStyle
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    PlatformCommissionRates {
        int CommissionRateID PK
        decimal Percentage
        datetime2 EffectiveFrom
        datetime2 EffectiveTo
        int ConfiguredByAdminUserID
        nvarchar ChangeReason
        datetime2 CreatedAt
    }
    Refunds {
        bigint RefundID PK
        bigint PaymentID
        int RequestedByUserID
        decimal Amount
        decimal Percentage
        nvarchar Reason
        nvarchar Status
        int ReviewedByAdminUserID
        datetime2 CreatedAt
        datetime2 ReviewedAt
        nvarchar ProviderRefundReference
        datetime2 CompletedAt
    }
    Roles {
        int RoleID PK
        nvarchar RoleName
    }
    SafetyAlertReviews {
        int SafetyAlertReviewID PK
        int SafetyAlertID
        int ReviewedByAdminUserID
        nvarchar Decision
        nvarchar ReviewNotes
        datetime2 ReviewedAt
        int EscalationRecipientUserID
        int FamilyPermissionEventID
        int TherapistAssignmentID
    }
    SafetyAlerts {
        int SafetyAlertID PK
        int PersonalUserID
        nvarchar AlertType
        nvarchar Severity
        nvarchar Source
        nvarchar Summary
        nvarchar Status
        datetime2 CreatedAt
        datetime2 ClosedAt
        uniqueidentifier SourceEventID
    }
    SharingCategories {
        int SharingCategoryID PK
        nvarchar CategoryName
    }
    SubscriptionPlans {
        int PlanID PK
        nvarchar PlanCode
        int PlanVersion
        nvarchar SubscriptionType
        nvarchar BillingPeriodCode
        decimal Price
        char CurrencyCode
        nvarchar PlanStatus
        datetime2 EffectiveFrom
        datetime2 EffectiveTo
        int CreatedByAdminUserID
        int ApprovedByAdminUserID
        datetime2 ApprovedAt
        datetime2 CreatedAt
    }
    Subscriptions {
        bigint SubscriptionID PK
        int UserID
        int PlanID
        nvarchar SubscriptionType
        nvarchar SubscriptionStatus
        bit IsCurrent
        datetime2 ValidFrom
        datetime2 ValidTo
        datetime2 TrialEndsAt
        datetime2 ActivatedAt
        nvarchar ActivationSource
        nvarchar PaymentReference
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    SupportGroupMemberships {
        int MembershipID PK
        int SupportGroupID
        int PersonalUserID
        datetime2 MembershipStartAt
        datetime2 MembershipEndAt
    }
    SupportGroupMessages {
        int SupportGroupMessageID PK
        int SupportGroupID
        int MembershipID
        int TherapistLeaderUserID
        nvarchar MessageContent
        datetime2 SentAt
    }
    SupportGroups {
        int SupportGroupID PK
        nvarchar GroupName
        nvarchar Description
        int LeaderTherapistID
        nvarchar GroupStatus
        datetime2 CreatedAt
    }
    SupportTickets {
        bigint TicketID PK
        int UserID
        nvarchar ContactEmail
        nvarchar Subject
        nvarchar Description
        nvarchar Category
        nvarchar Status
        int AssignedAdminUserID
        nvarchar Resolution
        datetime2 CreatedAt
        datetime2 ClosedAt
    }
    TherapistApplications {
        int ApplicationID PK
        int TherapistUserID
        int ApplicationNumber
        nvarchar ProfessionalTitle
        nvarchar Specialization
        nvarchar ExperienceSummary
        datetime2 SubmittedAt
        nvarchar ClinicLocation
        nvarchar ConsultationFormats
        nvarchar Languages
        smallint YearsExperience
        nvarchar Biography
    }
    TherapistApplicationStatusHistory {
        int ApplicationStatusHistoryID PK
        int ApplicationID
        nvarchar ApplicationStatus
        datetime2 ChangedAt
        int ChangedByAdminUserID
        nvarchar ReviewNotes
    }
    TherapistAssignments {
        int AssignmentID PK
        int PersonalUserID
        int TherapistUserID
        int SourceConsultationRequestID
        nvarchar Status
        datetime2 AssignedAt
        datetime2 EndedAt
        nvarchar Reason
    }
    TherapistAvailabilityWindows {
        int AvailabilityWindowID PK
        int TherapistUserID
        datetimeoffset StartsAt
        datetimeoffset EndsAt
        datetime2 CreatedAt
    }
    TherapistConversations {
        bigint ConversationID PK
        int AssignmentID
        datetime2 CreatedAt
        datetime2 ClosedAt
    }
    TherapistCredentials {
        int CredentialID PK
        int ApplicationID
        nvarchar CredentialType
        nvarchar CredentialName
        nvarchar IssuingOrganization
        nvarchar CredentialReference
        date IssueDate
        nvarchar FileReference
        nvarchar FileName
        nvarchar ContentType
        bigint FileSizeBytes
        datetime2 UploadedAt
    }
    TherapistFollowUps {
        int TherapistFollowUpID PK
        int SafetyAlertID
        int TherapistUserID
        int AssignedByAdminUserID
        nvarchar Status
        datetime2 DueAt
        nvarchar Notes
        datetime2 CreatedAt
        datetime2 CompletedAt
        int SafetyAlertReviewID
    }
    TherapistMessages {
        bigint MessageID PK
        bigint ConversationID
        int SenderUserID
        nvarchar MessageText
        datetime2 SentAt
    }
    TherapistPriceProposals {
        int PriceProposalID PK
        int TherapistUserID
        nvarchar ServiceType
        decimal Amount
        char Currency
        smallint DurationMinutes
        datetime2 SubmittedAt
    }
    TherapistPriceReviewHistory {
        int PriceReviewID PK
        int PriceProposalID
        nvarchar Decision
        int ReviewedByAdminUserID
        nvarchar ReviewNotes
        datetime2 ReviewedAt
    }
    TherapistProfiles {
        int TherapistUserID PK
        bit IsDirectoryListed
        nvarchar AvailabilityStatus
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    TherapistSessionRescheduleHistory {
        bigint RescheduleID PK
        int SessionID
        bigint PreviousProposalID
        bigint ReplacementProposalID
        datetime2 ChangedAt
    }
    TherapistSessions {
        int TherapistSessionID PK
        int ConsultationRequestID
        datetimeoffset SessionStartAt
        datetimeoffset SessionEndAt
        nvarchar SessionStatus
        datetime2 CreatedAt
        datetime2 UpdatedAt
        bigint AppointmentProposalID
    }
    TherapistSettlementAdjustments {
        bigint AdjustmentID PK
        bigint SettlementID
        bigint OriginalSettlementItemID
        bigint RefundID
        decimal GrossAdjustment
        decimal CommissionAdjustment
        decimal NetAdjustment
        datetime2 CreatedAt
    }
    TherapistSettlementItems {
        bigint SettlementItemID PK
        bigint SettlementID
        bigint PaymentID
        int CommissionRateID
        decimal CommissionPercentage
        decimal GrossAmount
        decimal RefundAmount
        decimal CommissionAmount
        decimal NetAmount
    }
    TherapistSettlements {
        bigint SettlementID PK
        int TherapistUserID
        date PeriodStart
        date PeriodEnd
        decimal GrossAmount
        decimal RefundAmount
        decimal CommissionAmount
        decimal NetAmount
        nvarchar Status
        int ReviewedByAdminUserID
        datetime2 CreatedAt
        datetime2 ApprovedAt
        datetime2 PaidAt
        nvarchar PaymentReference
        decimal AdjustmentNetAmount
    }
    TrustedContacts {
        bigint TrustedContactID PK
        int OwnerUserID
        nvarchar ContactName
        nvarchar ContactEmail
        nvarchar ContactPhone
        nvarchar Relationship
        nvarchar ConsentStatus
        datetime2 ConsentConfirmedAt
        bit IsActive
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    UserProfiles {
        int UserID PK
        nvarchar Phone
        date BirthDate
        nvarchar Pronouns
        nvarchar ProfilePhotoFileReference
        char PreferredLanguage
        datetime2 CreatedAt
        datetime2 UpdatedAt
        datetime2 OnboardingCompletedAt
    }
    Users {
        int UserID PK
        int RoleID
        nvarchar Email
        nvarchar PasswordHash
        nvarchar DisplayName
        nvarchar AccountStatus
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    Users ||--o{ CareRelationshipAgreementHistory : FK__CareRelat__Actor__5B78929E
    Users ||--o{ CareRelationshipAgreementHistory : FK__CareRelat__Perso__5A846E65
    ConsultationRequests ||--o{ CareRelationshipAgreementHistory : FK__CareRelat__Sourc__5C6CB6D7
    Users ||--o{ CareRelationshipAgreementHistory : FK__CareRelat__Thera__5D60DB10
    Users ||--o{ ClinicalNoteRevisions : FK__ClinicalN__Autho__61316BF4
    ClinicalNotes ||--o{ ClinicalNoteRevisions : FK__ClinicalN__Clini__603D47BB
    Users ||--o{ ClinicalNotes : FK__ClinicalN__Perso__6225902D
    TherapistSessions ||--o{ ClinicalNotes : FK__ClinicalN__Thera__6319B466
    Users ||--o{ ClinicalNotes : FK__ClinicalN__Thera__640DD89F
    Users ||--o{ GroupParticipationStatusHistory : FK__GroupPart__Actor__7BE56230
    GroupSessionParticipation ||--o{ GroupParticipationStatusHistory : FK__GroupPart__Parti__7AF13DF7
    Users ||--o{ GroupSessionLifecycleHistory : FK__GroupSess__Actor__7CD98669
    GroupSessions ||--o{ GroupSessionReviewHistory : FK__GroupSess__Group__02925FBF
    GroupSessions ||--o{ GroupSessionLifecycleHistory : FK__GroupSess__Group__7DCDAAA2
    GroupSessions ||--o{ GroupSessionParticipation : FK__GroupSess__Group__7EC1CEDB
    Users ||--o{ GroupSessionParticipation : FK__GroupSess__Perso__7FB5F314
    TherapistPriceProposals ||--o{ GroupSessions : FK__GroupSess__Price__047AA831
    Users ||--o{ GroupSessionParticipation : FK__GroupSess__Revie__00AA174D
    Users ||--o{ GroupSessionReviewHistory : FK__GroupSess__Revie__019E3B86
    SupportGroups ||--o{ GroupSessions : FK__GroupSess__Suppo__056ECC6A
    Users ||--o{ GroupSessions : FK__GroupSess__Thera__038683F8
    Users ||--o{ ManagedContent : FK__ManagedCo__Creat__084B3915
    Users ||--o{ ManagedContent : FK__ManagedCo__Updat__075714DC
    Users ||--o{ ModerationReports : FK__Moderatio__Repor__12C8C788
    Users ||--o{ ModerationReports : FK__Moderatio__Revie__14B10FFA
    Users ||--o{ SafetyAlerts : FK__SafetyAle__Perso__30592A6F
    Users ||--o{ SafetyAlertReviews : FK__SafetyAle__Revie__2E70E1FD
    SafetyAlerts ||--o{ SafetyAlertReviews : FK__SafetyAle__Safet__2F650636
    Users ||--o{ SupportTickets : FK__SupportTi__Assig__3AD6B8E2
    Users ||--o{ SupportTickets : FK__SupportTi__UserI__3BCADD1B
    Users ||--o{ TherapistFollowUps : FK__Therapist__Assig__473C8FC7
    TherapistSettlementItems ||--o{ TherapistSettlementAdjustments : FK__Therapist__Origi__52AE4273
    AppointmentProposals ||--o{ TherapistSessionRescheduleHistory : FK__Therapist__Previ__4EDDB18F
    Refunds ||--o{ TherapistSettlementAdjustments : FK__Therapist__Refun__53A266AC
    AppointmentProposals ||--o{ TherapistSessionRescheduleHistory : FK__Therapist__Repla__4FD1D5C8
    SafetyAlerts ||--o{ TherapistFollowUps : FK__Therapist__Safet__45544755
    TherapistSessions ||--o{ TherapistSessionRescheduleHistory : FK__Therapist__Sessi__4DE98D56
    TherapistSettlements ||--o{ TherapistSettlementAdjustments : FK__Therapist__Settl__54968AE5
    Users ||--o{ TherapistFollowUps : FK__Therapist__Thera__46486B8E
    Users ||--o{ AccountStatusHistory : FK_AccountStatusHistory_AdminUsers
    Users ||--o{ AccountStatusHistory : FK_AccountStatusHistory_Users
    Users ||--o{ ActivityEntries : FK_ActivityEntries_Users
    Users ||--o{ AdminPermissionAssignments : FK_AdminPermissionAssignments_AdminUsers
    Users ||--o{ AdminPermissionAssignments : FK_AdminPermissionAssignments_GrantedBy
    AdminPermissions ||--o{ AdminPermissionAssignments : FK_AdminPermissionAssignments_Permissions
    Users ||--o{ AdminPermissionAssignments : FK_AdminPermissionAssignments_RevokedBy
    AdminPermissions ||--o{ AdminRolePermissions : FK_AdminRolePermissions_Permissions
    Roles ||--o{ AdminRolePermissions : FK_AdminRolePermissions_Roles
    Users ||--o{ AiProcessingConsentEvents : FK_AiConsent_User
    ChatSessions ||--o{ AiRequests : FK_AiRequests_Chat
    AiProcessingConsentEvents ||--o{ AiRequests : FK_AiRequests_Consent
    JournalEntries ||--o{ AiRequests : FK_AiRequests_Journal
    Users ||--o{ AiRequests : FK_AiRequests_User
    Users ||--o{ AppointmentDecisionHistory : FK_AppointmentDecisions_Actor
    AppointmentProposals ||--o{ AppointmentDecisionHistory : FK_AppointmentDecisions_Proposal
    TherapistSessions ||--o{ AppointmentProposals : FK_AppointmentProposals_ReplacesSession
    ConsultationRequests ||--o{ AppointmentProposals : FK_AppointmentProposals_Request
    Users ||--o{ AppointmentProposals : FK_AppointmentProposals_Therapist
    Users ||--o{ AuditLogs : FK_AuditLogs_Users
    Users ||--o{ TherapistAvailabilityWindows : FK_Availability_Therapist
    ChatSessions ||--o{ ChatMessages : FK_ChatMessages_ChatSessions
    Users ||--o{ ChatSessions : FK_ChatSessions_Users
    Users ||--o{ ConsultationRequestConsentHistory : FK_ConsultationRequestConsentHistory_ChangedBy
    ConsultationRequests ||--o{ ConsultationRequestConsentHistory : FK_ConsultationRequestConsentHistory_RequestBeneficiary
    FamilyConnections ||--o{ ConsultationRequests : FK_ConsultationRequests_FamilyParticipants
    FamilyConnectionPermissionHistory ||--o{ ConsultationRequests : FK_ConsultationRequests_FamilyPermissionEvent
    Users ||--o{ ConsultationRequests : FK_ConsultationRequests_PersonalUser
    TherapistPriceReviewHistory ||--o{ ConsultationRequests : FK_ConsultationRequests_PriceReview
    Users ||--o{ ConsultationRequests : FK_ConsultationRequests_Requester
    Users ||--o{ ConsultationRequests : FK_ConsultationRequests_TherapistUser
    Users ||--o{ FamilyConnectionPermissionHistory : FK_FamilyConnectionPermissionHistory_ChangedBy
    FamilyConnections ||--o{ FamilyConnectionPermissionHistory : FK_FamilyConnectionPermissionHistory_Connection
    FamilyConnections ||--o{ FamilyConnectionPermissionHistory : FK_FamilyConnectionPermissionHistory_PersonalOwner
    Users ||--o{ FamilyConnections : FK_FamilyConnections_EndedBy
    Users ||--o{ FamilyConnections : FK_FamilyConnections_FamilyUser
    Users ||--o{ FamilyConnections : FK_FamilyConnections_PersonalUser
    Users ||--o{ FamilyConnections : FK_FamilyConnections_RequestedBy
    Users ||--o{ FamilyConnections : FK_FamilyConnections_RespondedBy
    FamilyOnboardingPreferences ||--o{ FamilyOnboardingGoals : FK_FamilyOnboardingGoals_Preferences
    UserProfiles ||--o{ FamilyOnboardingPreferences : FK_FamilyOnboardingPreferences_UserProfile
    SharingCategories ||--o{ FamilySharingConsentHistory : FK_FamilySharingConsentHistory_Categories
    FamilyConnections ||--o{ FamilySharingConsentHistory : FK_FamilySharingConsentHistory_Connections
    FamilyConnections ||--o{ FamilySharingConsentHistory : FK_FamilySharingConsentHistory_PersonalOwner
    Users ||--o{ FamilySharingConsentHistory : FK_FamilySharingConsentHistory_Users
    FamilyConnections ||--o{ FamilySupportMessages : FK_FamilySupportMessages_ConnectionParticipants
    Users ||--o{ FamilyLearningProgress : FK_FLP_Users
    FamilyLearningProgress ||--o{ FamilyPracticeAttempts : FK_FPA_Progress
    Users ||--o{ FamilySavedCareActivities : FK_FSCA_Users
    Users ||--o{ JournalEntries : FK_JournalEntries_Users
    MediaParticipants ||--o{ MediaAttendanceIntervals : FK_MediaAttendanceIntervals_Participant
    Users ||--o{ MediaModerationEvents : FK_MediaModerationEvents_Actor
    MediaRooms ||--o{ MediaModerationEvents : FK_MediaModerationEvents_Room
    MediaParticipants ||--o{ MediaModerationEvents : FK_MediaModerationEvents_RoomParticipant
    MediaRooms ||--o{ MediaParticipants : FK_MediaParticipants_Room
    Users ||--o{ MediaParticipants : FK_MediaParticipants_User
    GroupSessions ||--o{ MediaRooms : FK_MediaRooms_GroupSessions
    TherapistSessions ||--o{ MediaRooms : FK_MediaRooms_TherapistSessions
    MediaRooms ||--o{ MediaWebhookEvents : FK_MediaWebhookEvents_Room
    MediaParticipants ||--o{ MediaWebhookEvents : FK_MediaWebhookEvents_RoomParticipant
    TherapistMessages ||--o{ ModerationReports : FK_ModerationReports_TherapistMessage
    Users ||--o{ MoodEntries : FK_MoodEntries_Users
    Users ||--o{ NotificationPreferences : FK_NotificationPreferences_User
    FamilyConnections ||--o{ Notifications : FK_Notifications_Connection
    ConsultationRequests ||--o{ Notifications : FK_Notifications_ConsultationRequest
    FamilySharingConsentHistory ||--o{ Notifications : FK_Notifications_FamilySharingConsentEvent
    GroupSessions ||--o{ Notifications : FK_Notifications_GroupSession
    ModerationReports ||--o{ Notifications : FK_Notifications_ModerationReport
    GroupSessionParticipation ||--o{ Notifications : FK_Notifications_Participation
    FamilyConnectionPermissionHistory ||--o{ Notifications : FK_Notifications_PermissionEvent
    Users ||--o{ Notifications : FK_Notifications_Recipient
    SafetyAlertReviews ||--o{ Notifications : FK_Notifications_SafetyReview
    TherapistSettlements ||--o{ Notifications : FK_Notifications_Settlement
    Subscriptions ||--o{ Notifications : FK_Notifications_Subscription
    FamilySupportMessages ||--o{ Notifications : FK_Notifications_SupportMessage
    SupportTickets ||--o{ Notifications : FK_Notifications_SupportTicket
    ConsultationRequests ||--o{ Payments : FK_Pay_Consult
    GroupSessionParticipation ||--o{ Payments : FK_Pay_Group
    Subscriptions ||--o{ Payments : FK_Pay_Sub
    Users ||--o{ Payments : FK_Pay_User
    Users ||--o{ PlatformCommissionRates : FK_PCR_Admin
    PersonalOnboardingPreferences ||--o{ PersonalOnboardingActivities : FK_POA_Preferences
    PersonalOnboardingPreferences ||--o{ PersonalOnboardingGoals : FK_POG_Preferences
    PersonalOnboardingPreferences ||--o{ PersonalOnboardingInterests : FK_POI_Preferences
    UserProfiles ||--o{ PersonalOnboardingPreferences : FK_POP_Profile
    Users ||--o{ TherapistPriceProposals : FK_PriceProposals_Users
    TherapistPriceProposals ||--o{ TherapistPriceReviewHistory : FK_PriceReviews_Proposals
    Users ||--o{ TherapistPriceReviewHistory : FK_PriceReviews_Users
    Payments ||--o{ Refunds : FK_Refund_Payment
    Users ||--o{ Refunds : FK_Refund_Requester
    Users ||--o{ Refunds : FK_Refund_Reviewer
    TherapistAssignments ||--o{ SafetyAlertReviews : FK_SAR_CareAssignment
    FamilyConnectionPermissionHistory ||--o{ SafetyAlertReviews : FK_SAR_FamilyPermission
    Users ||--o{ SafetyAlertReviews : FK_SAR_Recipient
    Users ||--o{ SubscriptionPlans : FK_SubscriptionPlans_ApprovedBy
    Users ||--o{ SubscriptionPlans : FK_SubscriptionPlans_CreatedBy
    SubscriptionPlans ||--o{ Subscriptions : FK_Subscriptions_PlanType
    Users ||--o{ Subscriptions : FK_Subscriptions_User
    SupportGroups ||--o{ SupportGroupMemberships : FK_SupportGroupMemberships_Groups
    Users ||--o{ SupportGroupMemberships : FK_SupportGroupMemberships_Users
    SupportGroups ||--o{ SupportGroupMessages : FK_SupportGroupMessages_Groups
    Users ||--o{ SupportGroupMessages : FK_SupportGroupMessages_LeaderUsers
    SupportGroupMemberships ||--o{ SupportGroupMessages : FK_SupportGroupMessages_Memberships
    Users ||--o{ SupportGroups : FK_SupportGroups_LeaderUser
    Users ||--o{ TrustedContacts : FK_TC_Owner
    TherapistAssignments ||--o{ TherapistConversations : FK_TConv_Assignment
    SafetyAlertReviews ||--o{ TherapistFollowUps : FK_TFU_SafetyReview
    Users ||--o{ TherapistApplications : FK_TherapistApplications_Users
    Users ||--o{ TherapistApplicationStatusHistory : FK_TherapistApplicationStatusHistory_AdminUsers
    TherapistApplications ||--o{ TherapistApplicationStatusHistory : FK_TherapistApplicationStatusHistory_Applications
    Users ||--o{ TherapistAssignments : FK_TherapistAssignments_Personal
    ConsultationRequests ||--o{ TherapistAssignments : FK_TherapistAssignments_Request
    Users ||--o{ TherapistAssignments : FK_TherapistAssignments_Therapist
    TherapistApplications ||--o{ TherapistCredentials : FK_TherapistCredentials_Applications
    Users ||--o{ TherapistProfiles : FK_TherapistProfiles_Users
    AppointmentProposals ||--o{ TherapistSessions : FK_TherapistSessions_AppointmentProposal
    ConsultationRequests ||--o{ TherapistSessions : FK_TherapistSessions_ConsultationRequests
    TherapistConversations ||--o{ TherapistMessages : FK_TM_Conversation
    Users ||--o{ TherapistMessages : FK_TM_Sender
    Users ||--o{ TherapistSettlements : FK_TS_Reviewer
    Users ||--o{ TherapistSettlements : FK_TS_Therapist
    Payments ||--o{ TherapistSettlementItems : FK_TSI_Payment
    PlatformCommissionRates ||--o{ TherapistSettlementItems : FK_TSI_Rate
    TherapistSettlements ||--o{ TherapistSettlementItems : FK_TSI_Settlement
    Users ||--o{ UserProfiles : FK_UserProfiles_Users
    Roles ||--o{ Users : FK_Users_Roles

```
