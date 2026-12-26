using Microsoft.EntityFrameworkCore;
using Nafas.Models;
using Nafas.Services.SafetyWorkflow;

namespace Nafas.Data;

/// <summary>Small, database-backed notification operations scoped to the authenticated recipient.</summary>
public static class NotificationOperations
{
    public static async Task NotifyAdminsAsync(NafasDbContext db,string permission,long id,string key,DateTime now)
    {
        var admins=await db.Users.AsNoTracking().Where(u=>u.AccountStatus=="Active" && u.Role.RoleName=="Admin" &&
            u.AdminPermissionAssignmentAdminUsers.Any(a=>a.RevokedAt==null && a.Permission.PermissionCode=="admin.access") &&
            u.AdminPermissionAssignmentAdminUsers.Any(a=>a.RevokedAt==null && a.Permission.PermissionCode==permission))
            .Select(u=>u.UserId).ToListAsync();
        foreach(var admin in admins) AddOperationNotice(db,admin,id,key,now,permission=="support.manage");
    }
    public static async Task AddActiveOperationNoticeAsync(NafasDbContext db,int recipient,long id,string key,DateTime now,bool ticket)
    {
        if(await db.Users.AnyAsync(u=>u.UserId==recipient && u.AccountStatus=="Active"))
            AddOperationNotice(db,recipient,id,key,now,ticket);
    }
    public static void AddOperationNotice(NafasDbContext db,int recipient,long id,string key,DateTime now,bool ticket)
    {
        db.Notifications.Add(new Notification {RecipientUserId=recipient,NotificationType=ticket?"SupportTicketUpdate":"ModerationUpdate",
            ResourceKey=key,SupportTicketId=ticket?id:null,ModerationReportId=ticket?null:id,CreatedAt=now});
    }

    public static void AddSafetyFollowUp(NafasDbContext db, int therapistId, DateTime nowUtc)
    {
        // GeneralSafety has no sensitive reference or free-text payload. The destination rechecks ownership.
        db.Notifications.Add(new Notification { RecipientUserId = therapistId, NotificationType = "GeneralSafety",
            ResourceKey = "safety.followup.assigned", CreatedAt = nowUtc });
    }
    // The caller saves this notification in the same transaction as the event.
    public static void AddConsultationUpdate(NafasDbContext db, int recipientUserId, int requestId,
        DateTime nowUtc, string resourceKey)
    {
        if (resourceKey is not ("consultation.consent.requested" or "consultation.request.created" or
            "consultation.consent.updated" or "consultation.therapist.updated" or "appointment.proposed" or
            "appointment.decision" or "appointment.confirmed" or "care.activated" or "care.ended"))
            throw new ArgumentException("Unknown consultation notification key.", nameof(resourceKey));
        db.Notifications.Add(new Notification { RecipientUserId = recipientUserId, NotificationType = "ConsultationUpdate",
            ResourceKey = resourceKey, ConsultationRequestId = requestId, CreatedAt = nowUtc });
    }
    public static async Task<NotificationListViewModel> BuildListAsync(
        NafasDbContext db, int recipientUserId, string roleName)
    {
        var user=await db.Users.AsNoTracking().Where(u=>u.UserId==recipientUserId && u.AccountStatus=="Active")
            .Select(u=>new {Language=u.UserProfile!.PreferredLanguage}).SingleOrDefaultAsync();
        if(user is null)return new NotificationListViewModel();
        bool support=await AdminOperations.CanAsync(db,recipientUserId,"support.manage");
        bool moderation=await AdminOperations.CanAsync(db,recipientUserId,"moderation.manage");
        var tips = await IsEducationalTipsEnabledAsync(db, recipientUserId);
        var visibleSafetyIds = SafetyWorkflowOperations.VisibleFamilyNotices(db, recipientUserId).Select(n => n.NotificationId);
        var notifications = await db.Notifications.AsNoTracking()
            .Where(n => n.SafetyAlertReviewId == null || visibleSafetyIds.Contains(n.NotificationId))
            .Where(item => item.RecipientUserId == recipientUserId && item.DismissedAt == null &&
                           (tips || item.NotificationType != "EducationalTip") && (item.ResourceKey!="support.created" || roleName!="Admin" || support) && (item.ResourceKey!="moderation.created" || roleName!="Admin" || moderation))
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.NotificationId)
            .Take(50)
            .Select(item => new
            {
                item.SupportTicketId,item.ModerationReportId,
                item.ConsultationRequestId,item.SettlementId,item.SafetyAlertReviewId,
                item.NotificationId,
                item.NotificationType,
                item.ResourceKey,
                item.CreatedAt,
                item.ReadAt
            })
            .ToListAsync();

        var unreadCount = await db.Notifications.AsNoTracking()
            .CountAsync(item => (item.SafetyAlertReviewId == null || visibleSafetyIds.Contains(item.NotificationId)) && item.RecipientUserId == recipientUserId &&
                                item.ReadAt == null && item.DismissedAt == null &&
                                (tips || item.NotificationType != "EducationalTip") && (item.NotificationType!="SupportTicketUpdate" || roleName!="Admin" || support) && (item.NotificationType!="ModerationUpdate" || roleName!="Admin" || moderation));

        return new NotificationListViewModel
        {
            UnreadCount = unreadCount,
            ReceiveEducationalTips = tips,
            Items = notifications.Select(item => new NotificationListItemViewModel
            {
                NotificationId = item.NotificationId,
                DisplayText = item.SafetyAlertReviewId.HasValue
                    ? (user.Language == "ar" ? "يتوفر تحديث دعم وفق أذونات المشاركة الحالية." : "A support update is available under current sharing permissions.")
                    : OperationText(item.NotificationType,item.ResourceKey,user.Language) ?? SafeDisplayText(item.NotificationType, item.ResourceKey),
                TargetPath = item.SafetyAlertReviewId.HasValue ? "/SafetyWorkflow/FamilyNotice?notificationId=" + item.NotificationId
                    : item.NotificationType=="SupportTicketUpdate" && item.SupportTicketId.HasValue
                    ? (roleName=="Admin" && item.ResourceKey=="support.created"?"/Admin/SupportCenter?ticketId=":"/Shared/TicketNotice?ticketId=")+item.SupportTicketId
                    : item.NotificationType=="ModerationUpdate" && item.ModerationReportId.HasValue
                    ? (roleName=="Admin" && item.ResourceKey=="moderation.created"?"/Admin/ReportsModeration?reportId=":"/Shared/ReportNotice?reportId=")+item.ModerationReportId
                                        : item.NotificationType == "SettlementUpdate" && item.SettlementId.HasValue && roleName=="Therapist"
                    ? "/Therapist/Earnings"
                    : item.NotificationType == "ConsultationUpdate" && item.ConsultationRequestId.HasValue &&
                      item.ResourceKey.StartsWith("appointment.", StringComparison.Ordinal)
                    ? "/Appointments/Index?requestId=" + item.ConsultationRequestId
                    : item.NotificationType == "GroupParticipation" && item.ResourceKey == "group.participation.payment.received" && roleName == "Therapist"
                    ? "/Therapist/GroupSessions"
                    : SafeTargetPath(item.NotificationType, roleName),
                CreatedAtUtc = item.CreatedAt,
                IsRead = item.ReadAt != null
            }).ToList()
        };
    }

    public static async Task<bool> IsEducationalTipsEnabledAsync(NafasDbContext db, int userId)
    {
        return await db.NotificationPreferences.AsNoTracking()
            .Where(item => item.UserId == userId && item.NotificationType == "EducationalTip")
            .Select(item => (bool?)item.IsEnabled)
            .SingleOrDefaultAsync() ?? false;
    }

    public static async Task<bool> SetEducationalTipsAsync(
        NafasDbContext db, int userId, string expectedRole, bool enabled)
    {
        var user = await db.Users.AsNoTracking().Include(item => item.Role)
            .SingleOrDefaultAsync(item => item.UserId == userId && item.AccountStatus == "Active");
        if (user?.Role.RoleName != expectedRole ||
            expectedRole is not ("Personal User" or "Family Member")) return false;

        var preference = await db.NotificationPreferences
            .SingleOrDefaultAsync(item => item.UserId == userId && item.NotificationType == "EducationalTip");
        if (preference is null)
        {
            preference = new NotificationPreference
            {
                UserId = userId,
                NotificationType = "EducationalTip",
                IsEnabled = enabled,
                UpdatedAt = DateTime.UtcNow
            };
            db.NotificationPreferences.Add(preference);
        }
        else
        {
            preference.IsEnabled = enabled;
            preference.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        return true;
    }

    public static async Task<bool> MarkReadAsync(NafasDbContext db, int recipientUserId, long notificationId)
    {
        var item = await db.Notifications.SingleOrDefaultAsync(notification =>
            notification.NotificationId == notificationId && notification.RecipientUserId == recipientUserId);
        if (item is null) return false;
        if (item.SafetyAlertReviewId is int review && !await SafetyWorkflowOperations.CanReadFamilyNoticeAsync(db, recipientUserId, review)) return false;
        if (item.ReadAt is null)
        {
            item.ReadAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        return true;
    }

    public static async Task<int> MarkAllReadAsync(NafasDbContext db, int recipientUserId)
    {
        var now = DateTime.UtcNow;
        var visibleSafetyIds = SafetyWorkflowOperations.VisibleFamilyNotices(db, recipientUserId).Select(n => n.NotificationId);
        var unread = await db.Notifications
            .Where(item => (item.SafetyAlertReviewId == null || visibleSafetyIds.Contains(item.NotificationId)) && item.RecipientUserId == recipientUserId && item.ReadAt == null && item.DismissedAt == null)
            .ToListAsync();
        foreach (var item in unread) item.ReadAt = now;
        await db.SaveChangesAsync();
        return unread.Count;
    }

    public static Notification CreateSupportMessageNotification(
        int recipientUserId, long messageId, bool appreciation, DateTime nowUtc)
    {
        return new Notification
        {
            RecipientUserId = recipientUserId,
            NotificationType = "SupportMessage",
            ResourceKey = appreciation
                ? "family.support.message.appreciated"
                : "family.support.message.received",
            FamilySupportMessageId = messageId,
            CreatedAt = nowUtc
        };
    }

    public static Notification CreateConsultationUpdateNotification(
        int recipientUserId, int consultationRequestId, DateTime nowUtc)
    {
        return new Notification
        {
            RecipientUserId = recipientUserId,
            NotificationType = "ConsultationUpdate",
            ResourceKey = "family.consultation.consent.updated",
            ConsultationRequestId = consultationRequestId,
            CreatedAt = nowUtc
        };
    }

    private static string? OperationText(string type,string key,string? language)
    {
        bool ar=language=="ar";
        return (type,key) switch {
                    ("SettlementUpdate","settlement.draft")=>ar?"أُنشئت مسودة التسوية.":"A settlement draft is ready.",
          ("SettlementUpdate","settlement.approved")=>ar?"اعتُمدت التسوية.":"Your settlement was approved.",
          ("SettlementUpdate","settlement.completed")=>ar?"اكتملت التسوية التجريبية.":"Your demo settlement was completed.",
          ("SettlementUpdate","settlement.adjusted")=>ar?"سُجّل تعديل على التسوية.":"A settlement adjustment was recorded.",
          ("GroupParticipation","group.lifecycle.cancelled")=>ar?"أُلغيت الجلسة الجماعية.":"The group session was cancelled.",
          ("GroupParticipation","group.refund.completed")=>ar?"اكتمل الاسترداد التجريبي.":"Your demo refund was completed.",
          ("GroupParticipation","group.refund.rejected")=>ar?"رُفض طلب الاسترداد التجريبي.":"Your demo refund request was rejected.",
          ("SubscriptionUpdate","subscription.renewal.cancelled")=>ar?"أُلغي تجديد الاشتراك وتظل الفترة المعتمدة سارية.":"Renewal was cancelled. The approved period remains valid.",
          ("ConsultationUpdate","appointment.proposed")=>ar?"اقتُرح موعد للاستشارة.":"An appointment was proposed.",
          ("ConsultationUpdate","appointment.decision")=>ar?"تم تحديث قرار الموعد.":"The appointment decision was updated.",
          ("ConsultationUpdate","appointment.confirmed")=>ar?"تم تأكيد موعد الاستشارة.":"The appointment was confirmed.",
          ("ConsultationUpdate","care.activated")=>ar?"بدأت علاقة الرعاية بموافقة الطرفين.":"Mutual care was activated.",
          ("ConsultationUpdate","care.ended")=>ar?"انتهت علاقة الرعاية.":"The care relationship ended.",
          ("SubscriptionUpdate","subscription.demo.activated")=>ar?"فُعّل اشتراكك التجريبي.":"Your demo subscription is active.",
          ("SubscriptionUpdate","subscription.demo.not-activated")=>ar?"لم يُفعّل الاشتراك التجريبي.":"Your demo subscription was not activated.",
          ("ConsultationUpdate","consultation.payment.demo")=>ar?"سُجل الدفع التجريبي للاستشارة.":"Your demo consultation payment was recorded.",
          ("ConsultationUpdate","consultation.payment.demo.failed")=>ar?"لم يكتمل الدفع التجريبي للاستشارة.":"Your demo consultation payment did not complete.",
          ("ConsultationUpdate","refund.demo.completed")=>ar?"اكتمل الاسترداد التجريبي.":"Your demo refund was completed.",
          ("ConsultationUpdate","refund.demo.pending")=>ar?"طلب الاسترداد التجريبي قيد المراجعة.":"Your demo refund is awaiting review.",
          ("ConsultationUpdate","refund.demo.rejected")=>ar?"رُفض طلب الاسترداد التجريبي.":"Your demo refund request was rejected.",
          ("ConsultationUpdate","consultation.appointment.cancelled")=>ar?"أُلغي موعد الاستشارة.":"The consultation appointment was cancelled.",
          ("GroupParticipation","group.participation.payment.received")=>ar?"وُثّق دفع مشاركة في جلستك الجماعية.":"A payment was verified for your group session.",
          ("GroupParticipation","group.participation.paid")=>ar?"سُجل الدفع التجريبي للمشاركة.":"Your demo participation payment was recorded.",
          ("SupportTicketUpdate","support.created")=>ar?"طلب دعم جديد.":"A new support ticket is available.",
          ("SupportTicketUpdate","support.in-review")=>ar?"طلب الدعم قيد المراجعة.":"Your support ticket is under review.",
          ("SupportTicketUpdate","support.resolved")=>ar?"تم حل طلب الدعم.":"Your support ticket was resolved.",
          ("SupportTicketUpdate","support.closed")=>ar?"أُغلق طلب الدعم.":"Your support ticket was closed.",
          ("ModerationUpdate","moderation.created")=>ar?"بلاغ جديد للمراجعة.":"A new report is available.",
          ("ModerationUpdate","moderation.resolved")=>ar?"اكتملت مراجعة البلاغ.":"Your report review is complete.",
          ("ModerationUpdate","moderation.dismissed")=>ar?"أُغلق البلاغ بعد المراجعة.":"Your report was dismissed.",
          _=>null
        };
    }

    private static string SafeDisplayText(string type, string resourceKey)
    {
        return (type, resourceKey) switch
        {
            ("ConnectionRequest", _) => "A new connection request is waiting for you.",
            ("ConnectionDecision", _) => "A connection request was updated.",
            ("PermissionChanged", "family.consent.mood-summary.granted") => "Mood summary sharing permission was granted.",
            ("PermissionChanged", "family.consent.mood-summary.revoked") => "Mood summary sharing permission was revoked.",
            ("PermissionChanged", "family.consent.activity-summary.granted") => "Activity summary sharing permission was granted.",
            ("PermissionChanged", "family.consent.activity-summary.revoked") => "Activity summary sharing permission was revoked.",
            ("PermissionChanged", _) => "A sharing permission was updated.",
            ("SupportMessage", "family.support.message.appreciated") => "Someone appreciated your support message.",
            ("SupportMessage", _) => "You received a supportive message.",
            ("ConsultationUpdate", "consultation.consent.requested") => "A consultation request needs your consent.",
            ("ConsultationUpdate", "consultation.request.created") => "A new consultation request is available.",
            ("ConsultationUpdate", "consultation.consent.updated") => "Consultation consent was updated.",
            ("ConsultationUpdate", "consultation.therapist.updated") => "The therapist updated a consultation request.",
            ("ConsultationUpdate", _) => "A consultation request was updated.",
            ("SubscriptionUpdate", "subscription.trial.activated") => "Your free trial has started.",
            ("SubscriptionUpdate", "subscription.trial.expired") => "Your free trial has expired.",
            ("SubscriptionUpdate", _) => "A subscription status was updated.",
            ("GeneralSafety", _) => "There is a safety-related update for you.",
            ("GroupReview", "group.review.approved") => "Your group session was approved.",
            ("GroupReview", "group.review.rejected") => "Your group session was rejected.",
            ("GroupReview", _) => "Your group session needs changes.",
            ("GroupParticipation", "group.participation.expired") => "Your reservation expired.",
            ("GroupParticipation", "group.participation.promoted") => "Your waitlist position was promoted.",
            ("GroupParticipation", _) => "Your group participation was updated.",
            ("EducationalTip", _) => "A new educational resource is available.",
            _ => "You have a new Nafas update."
        };
    }

    private static string SafeTargetPath(string type, string roleName)
    {
        return type switch
        {
            "ConnectionRequest" or "ConnectionDecision" => roleName == "Family Member"
                ? "/Family/MyLovedOnes" : "/Personal/Profile#family-connections",
            "PermissionChanged" => roleName == "Family Member"
                ? "/Family/MyLovedOnes" : "/Personal/Profile#family-connections",
            "SupportMessage" => roleName == "Personal User"
                ? "/Personal/Dashboard#support-corner-title" : "/Family/MyLovedOnes",
            "ConsultationUpdate" => roleName == "Therapist" ? "/Therapist/ConsultationsRequests" :
                roleName == "Family Member" ? "/Family/Consultations" : "/Personal/Session?tab=sessions-tab",
            "SubscriptionUpdate" => roleName == "Family Member" ? "/Family/ProfileSettings#subscription" : "/Personal/Profile#subscription",
            "GeneralSafety" when roleName == "Therapist" => "/Therapist/AlertsFollowUp",
            "GroupReview" when roleName == "Therapist" => "/Therapist/GroupSessions",
            "GroupParticipation" when roleName == "Personal User" => "/Personal/Session?tab=sessions-tab",
            _ => roleName == "Family Member" ? "/Family/Dashboard" : "/Personal/Dashboard"
        };
    }
}

