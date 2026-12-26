"use strict";
(function () {
  const state = window.NafasAdminState;
  const account = state?.activeAccount();
  if (!account) { location.replace("/Account/Login"); return; }

  const pageActions = {
    "admin-dashboard.html": "Dashboard",
    "admin-profile-settings.html": "ProfileSettings",
    "content-management.html": "ContentManagement",
    "family-connections.html": "FamilyConnections",
    "finance-revenue.html": "FinanceRevenue",
    "reports-analytics.html": "ReportsAnalytics",
    "reports-moderation.html": "ReportsModeration",
    "roles-permissions.html": "RolesPermissions",
    "safety-alerts.html": "SafetyAlerts",
    "security-audit-logs.html": "SecurityAuditLogs",
    "sessions-consultations.html": "SessionsConsultations",
    "support-center.html": "SupportCenter",
    "therapist-management.html": "TherapistManagement",
    "user-management.html": "UserManagement"
  };
  const actionPages = Object.fromEntries(Object.entries(pageActions).map(([page, action]) => [action.toLowerCase(), page]));
  const pagePermissions = {
    "admin-dashboard.html": "dashboard.view",
    "user-management.html": "users.view",
    "therapist-management.html": "therapists.manage",
    "family-connections.html": "connections.view",
    "safety-alerts.html": "safety.manage",
    "sessions-consultations.html": "sessions.manage",
    "content-management.html": "content.view",
    "reports-analytics.html": "analytics.view",
    "roles-permissions.html": "roles.view",
    "security-audit-logs.html": "audit.view",
    "admin-profile-settings.html": "profile.view",
    "reports-moderation.html": "moderation.manage",
    "support-center.html": "support.view",
    "finance-revenue.html": "finance.manage"
  };
  const segment = location.pathname.toLowerCase().replace(/\/+$/, "").split("/").pop();
  const currentPage = actionPages[segment] || segment;
  const mvcMode = Boolean(actionPages[segment]);
  const routeForPage = page => mvcMode ? "/Admin/" + pageActions[page] : page;
  const pageForHref = href => {
    try {
      const target = new URL(href, location.href).pathname.toLowerCase().replace(/\/+$/, "").split("/").pop();
      return actionPages[target] || target;
    } catch (_) { return ""; }
  };

  if (!state.can(pagePermissions[currentPage] || "dashboard.view", account.email)) {
    const fallback = Object.entries(pagePermissions).find(([, permission]) => state.can(permission, account.email));
    location.replace(fallback ? routeForPage(fallback[0]) : "/Account/Login");
    return;
  }

  document.addEventListener("DOMContentLoaded", function () {
    const nav = document.querySelector(".sidebar-nav");
    const extraLinks = [
      { page: "finance-revenue.html", label: "Finance & Revenue", permission: "finance.view" },
      { page: "reports-moderation.html", label: "Reports & Moderation", permission: "moderation.view" },
      { page: "support-center.html", label: "Support Center", permission: "support.view" }
    ];
    if (nav) extraLinks.forEach(item => {
      const target = routeForPage(item.page);
      const exists = [...nav.querySelectorAll(".nav-link")].some(link => {
        const href = link.getAttribute("href");
        return href === target || href === item.page;
      });
      if (!exists) {
        const link = document.createElement("a");
        link.className = "nav-link";
        link.href = target;
        link.textContent = item.label;
        link.dataset.adminPermission = item.permission;
        nav.append(link);
      }
    });

    document.querySelectorAll(".sidebar-nav .nav-link").forEach(link => {
      const page = pageForHref(link.getAttribute("href"));
      const permission = pagePermissions[page] || "dashboard.view";
      if (!state.can(permission, account.email)) link.hidden = true;
      const active = page === currentPage;
      link.classList.toggle("active", active);
      if (active) link.setAttribute("aria-current", "page");
      else link.removeAttribute("aria-current");
    });
    document.querySelectorAll("[data-admin-permission]").forEach(control => {
      if (!state.can(control.dataset.adminPermission, account.email)) control.hidden = true;
    });

    const sidebar = document.getElementById("admin-sidebar");
    const overlay = document.getElementById("admin-sidebar-overlay");
    const menu = document.getElementById("admin-menu-button");
    function setMenu(open) {
      if (!sidebar || !overlay || !menu) return;
      sidebar.classList.toggle("open", open);
      overlay.classList.toggle("visible", open);
      menu.setAttribute("aria-expanded", String(open));
    }
    menu?.addEventListener("click", () => setMenu(!sidebar.classList.contains("open")));
    overlay?.addEventListener("click", () => setMenu(false));
    document.addEventListener("keydown", event => { if (event.key === "Escape") setMenu(false); });
    window.addEventListener("resize", () => { if (innerWidth > 820) setMenu(false); });
    document.querySelectorAll(".logout-link").forEach(link => link.addEventListener("click", () => sessionStorage.removeItem("nafas.activeDemoAccount.v1")));
  });
})();