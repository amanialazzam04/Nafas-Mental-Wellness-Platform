using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Nafas.Data;

namespace Nafas.Filters;

public sealed class AdminPermissionFilter : IAsyncAuthorizationFilter
{
    private static readonly IReadOnlyDictionary<string, string> ActionPermissions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["TherapistPricing"] = "pricing.manage",
            ["ReviewTherapistPrice"] = "pricing.manage",
            ["Index"] = "admin.access",
            ["Dashboard"] = "admin.access",
            ["ProfileSettings"] = "admin.access",
            ["UserManagement"] = "admin.users.manage",
            ["ChangeAccountStatus"] = "admin.users.manage",
            ["AccountHistory"] = "admin.users.manage",
            ["TherapistManagement"] = "therapist.applications.review",
            ["TherapistApplicationDetails"] = "therapist.applications.review",
            ["ReviewTherapistApplication"] = "therapist.applications.review",
            ["TherapistApplicationDocument"] = "therapist.documents.review",
            ["ContentManagement"] = "content.manage",
            ["SaveContent"] = "content.manage",
            ["SetContentStatus"] = "content.manage",
            ["UpdateTicket"] = "support.manage",
            ["ReviewReport"] = "moderation.manage",
            ["FamilyConnections"] = "family.connections.manage",
            ["FinanceRevenue"] = "finance.manage",
            ["Notifications"] = "admin.access",
            ["AdminNotifications"] = "admin.access",
            ["ReadAdminNotification"] = "admin.access",
            ["SaveAdminProfile"] = "admin.access",
            ["SetAdminLanguage"] = "admin.access",
            ["SaveSubscriptionPlan"] = "pricing.manage",
            ["ReviewSubscriptionPlan"] = "pricing.manage",
            ["SaveCommission"] = "finance.manage",
            ["ReportsAnalytics"] = "reports.analytics.view",
            ["ReportedMessage"] = "moderation.manage",
            ["ReportsModeration"] = "moderation.manage",
            ["RolesPermissions"] = "admin.permissions.manage",
            ["GrantPermission"] = "admin.permissions.manage",
            ["RevokePermission"] = "admin.permissions.manage",
            ["SafetyAlerts"] = "safety.alerts.review",
            ["ReviewSafetyAlert"] = "safety.alerts.review",
            ["AssignSafetyFollowUp"] = "safety.followup.assign",
            ["ReviewGroupSession"] = "sessions.consultations.manage",
            ["ApproveGroupPrice"] = "pricing.manage",
            ["SecurityAuditLogs"] = "auditlogs.review",
            ["SessionsConsultations"] = "sessions.consultations.manage",
            ["SupportCenter"] = "support.manage"
        };

    private readonly NafasDbContext _db;

    public AdminPermissionFilter(NafasDbContext db)
    {
        _db = db;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var action = context.RouteData.Values["action"]?.ToString();
        var userIdText = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (action is null || userIdText is null || !int.TryParse(userIdText, out var userId) ||
            !ActionPermissions.TryGetValue(action, out var permissionCode))
        {
            context.Result = new ForbidResult();
            return;
        }

        if (!await _db.Users.AsNoTracking().AnyAsync(u => u.UserId == userId &&
                u.AccountStatus == "Active" && u.Role.RoleName == "Admin"))
        {
            context.Result = new ForbidResult();
            return;
        }
        if (!await AdminOperations.CanAsync(_db, userId, "admin.access"))
        {
            context.Result = new ForbidResult();
            return;
        }
        context.HttpContext.Items["AdminLanguage"] = await _db.UserProfiles.AsNoTracking()
            .Where(p => p.UserId == userId).Select(p => p.PreferredLanguage).SingleOrDefaultAsync();

        if (string.Equals(action, "FinanceRevenue", StringComparison.OrdinalIgnoreCase))
        {
            if (!await PersonalFinanceOperations.CanFinanceAsync(_db,userId,"finance.manage") &&
                !await PersonalFinanceOperations.CanFinanceAsync(_db,userId,"pricing.manage"))
                context.Result = new ForbidResult();
            return;
        }
        var userGrant = await _db.AdminPermissionAssignments.AsNoTracking()
            .AnyAsync(grant => grant.AdminUserId == userId && grant.RevokedAt == null &&
                               grant.Permission.PermissionCode == permissionCode);

        if (!userGrant)
        {
            context.Result = new ForbidResult();
        }
    }
}
