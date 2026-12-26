namespace Nafas.Middleware;

public sealed class LegacyPortalPageMiddleware
{
    private static readonly IReadOnlyDictionary<string, string> RouteMap = BuildRouteMap();
    private readonly RequestDelegate _next;

    public LegacyPortalPageMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant();
        if (path is not null && RouteMap.TryGetValue(path, out var route))
        {
            context.Response.Redirect(route);
            return;
        }

        await _next(context);
    }

    private static IReadOnlyDictionary<string, string> BuildRouteMap()
    {
        var routes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["/loginpage/login.html"] = "/Account/Login",
            ["/loginpage/register.html"] = "/Account/Register"
        };

        AddPortalRoutes(routes, "personal", "Personal", new Dictionary<string, string>
        {
            ["dashbord.html"] = "Dashboard", ["ai-support.html"] = "AISupport", ["journal.html"] = "Journal",
            ["onboarding.html"] = "Onboarding", ["profile.html"] = "Profile", ["session.html"] = "Session",
            ["wellness.html"] = "Wellness"
        });
        AddPortalRoutes(routes, "family", "Family", new Dictionary<string, string>
        {
            ["family.html"] = "Index", ["family-dashboard.html"] = "Dashboard", ["academy.html"] = "Academy",
            ["consultations.html"] = "Consultations", ["family-profile-settings.html"] = "ProfileSettings",
            ["help-safety.html"] = "HelpSafety", ["my-loved-ones.html"] = "MyLovedOnes", ["onboarding.html"] = "Onboarding",
            ["practice-conversations.html"] = "PracticeConversations", ["shared-wellness.html"] = "SharedWellness",
            ["support-guidance.html"] = "SupportGuidance"
        });
        AddPortalRoutes(routes, "therapist", "Therapist", new Dictionary<string, string>
        {
            ["therapist.html"] = "Index", ["therapist-dashboard.html"] = "Dashboard", ["therapist-application.html"] = "Application",
            ["alerts-follow-up.html"] = "AlertsFollowUp", ["client-details.html"] = "ClientDetails", ["clinical-notes.html"] = "ClinicalNotes",
            ["consultations-requests.html"] = "ConsultationsRequests", ["group-sessions.html"] = "GroupSessions", ["my-clients.html"] = "MyClients",
            ["reports-progress.html"] = "ReportsProgress", ["sessions.html"] = "Sessions", ["therapist-chat.html"] = "TherapistChat",
            ["therapist-earnings.html"] = "Earnings", ["therapist-profile-settings.html"] = "ProfileSettings"
        });
        AddPortalRoutes(routes, "admin", "Admin", new Dictionary<string, string>
        {
            ["admin.html"] = "Index", ["admin-dashboard.html"] = "Dashboard", ["admin-profile-settings.html"] = "ProfileSettings",
            ["content-management.html"] = "ContentManagement", ["family-connections.html"] = "FamilyConnections", ["finance-revenue.html"] = "FinanceRevenue",
            ["reports-analytics.html"] = "ReportsAnalytics", ["reports-moderation.html"] = "ReportsModeration", ["roles-permissions.html"] = "RolesPermissions",
            ["safety-alerts.html"] = "SafetyAlerts", ["security-audit-logs.html"] = "SecurityAuditLogs", ["sessions-consultations.html"] = "SessionsConsultations",
            ["support-center.html"] = "SupportCenter", ["therapist-management.html"] = "TherapistManagement", ["user-management.html"] = "UserManagement"
        });

        return routes;
    }

    private static void AddPortalRoutes(Dictionary<string, string> routes, string folder, string controller, IReadOnlyDictionary<string, string> pages)
    {
        foreach (var page in pages)
        {
            routes[$"/{folder}/{page.Key}"] = $"/{controller}/{page.Value}";
        }
    }
}
