"use strict";
(function () {
  const KEYS = { roles: "nafas.adminRoles.v1", audit: "nafas.adminAudit.v1", notifications: "nafas.adminNotifications.v1", restrictions: "nafas.adminRestrictions.v1" };
  const PERMISSIONS = {
    "super-admin": ["dashboard.view", "users.view", "users.manage", "users.appeals", "therapists.view", "therapists.manage", "connections.view", "sessions.view", "sessions.manage", "finance.view", "finance.manage", "safety.view", "safety.manage", "moderation.view", "moderation.manage", "content.view", "content.manage", "analytics.view", "roles.view", "roles.manage", "audit.view", "support.view", "support.manage", "notifications.view", "profile.view"],
    "safety-team": ["dashboard.view", "safety.view", "safety.manage", "notifications.view", "profile.view"],
    "finance-team": ["dashboard.view", "finance.view", "finance.manage", "notifications.view", "profile.view"],
    "content-team": ["dashboard.view", "content.view", "content.manage", "notifications.view", "profile.view"],
    "support-team": ["dashboard.view", "users.view", "users.appeals", "moderation.view", "moderation.manage", "support.view", "support.manage", "notifications.view", "profile.view"]
  };
  const ADMIN_ROUTES = {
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
  function routeForPage(value) {
    const raw = String(value || "admin-dashboard.html");
    let url;
    try { url = new URL(raw, window.location.href); } catch (_) { return raw; }
    const segment = url.pathname.split("/").pop().toLowerCase();
    const action = ADMIN_ROUTES[segment] || Object.values(ADMIN_ROUTES).find(item => item.toLowerCase() === segment);
    return action ? "/Admin/" + action + url.search + url.hash : raw;
  }
  function read(key, fallback) { try { const value = JSON.parse(localStorage.getItem(key) || "null"); return value == null ? fallback : value; } catch (_) { return fallback; } }
  function write(key, value) { try { localStorage.setItem(key, JSON.stringify(value)); return true; } catch (_) { return false; } }
  function activeAccount() { try { const account = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); return account?.role === "admin" && typeof account.email === "string" ? { ...account, email: account.email.toLowerCase().trim() } : null; } catch (_) { return null; } }
  function roleFor(email) { const id = String(email || "").toLowerCase().trim(), row = read(KEYS.roles, {})[id]; if (row) return row.active === false ? null : row.role; return id === "admin.demo@nafas.local" ? "super-admin" : null; }
  function can(permission, email = activeAccount()?.email) { const role = roleFor(email); return Boolean(role && PERMISSIONS[role]?.includes(permission)); }
  function auditRows() { const rows = read(KEYS.audit, []); return Array.isArray(rows) ? rows : []; }
  function recordAudit(event, meta = {}) {
    const active = activeAccount(); if (!active || !event?.action || !event?.targetId) return false;
    const rows = auditRows(), timestamp = meta.timestamp || new Date().toISOString(), id = `${event.action}:${event.targetId}:${timestamp}`;
    if (rows.some(row => row.id === id)) return false;
    rows.push({ id, adminId: active.email, adminRole: roleFor(active.email), action: String(event.action), targetId: String(event.targetId), timestamp, ...(event.reason ? { reason: String(event.reason).slice(0, 500) } : {}), ...(event.previousStatus ? { previousStatus: String(event.previousStatus) } : {}), ...(event.newStatus ? { newStatus: String(event.newStatus) } : {}) });
    return write(KEYS.audit, rows.slice(-5000));
  }
  function notify(event) {
    if (!event?.id || !event?.type || !event?.permission) return false;
    const rows = read(KEYS.notifications, []); if (!Array.isArray(rows) || rows.some(row => row.id === event.id)) return false;
    rows.push({ id: String(event.id), type: String(event.type), permission: String(event.permission), title: String(event.title || event.type), href: String(event.href || "admin-dashboard.html"), createdAt: event.createdAt || new Date().toISOString(), readBy: [] });
    return write(KEYS.notifications, rows.slice(-1000));
  }
  function notifications(email = activeAccount()?.email) { return read(KEYS.notifications, []).filter(row => can(row.permission, email)); }
  function markNotificationRead(id, email = activeAccount()?.email) { if (!can("notifications.view", email)) return false; const all = read(KEYS.notifications, []); let changed = false; all.forEach(row => { row.readBy = Array.isArray(row.readBy) ? row.readBy : []; if (row.id === id && !row.readBy.includes(email)) { row.readBy.push(email); changed = true; } }); return changed && write(KEYS.notifications, all); }
  function restrictionRows() { const rows = read(KEYS.restrictions, {}); return rows && typeof rows === "object" && !Array.isArray(rows) ? rows : {}; }
  function transitionRestriction(current = { status: "active", history: [] }, action, details = {}, timestamp = new Date().toISOString(), adminId = activeAccount()?.email) {
    const reason = String(details.reason || "").trim(); if (!reason) return null;
    const previousStatus = current.status || "active", nextStatus = action === "suspend" ? "suspended" : action === "ban" ? "banned" : action === "reactivate" ? "active" : null;
    if (!nextStatus || (action === "suspend" && (!details.until || Number.isNaN(Date.parse(details.until)) || Date.parse(details.until) <= Date.parse(timestamp)))) return null;
    if (previousStatus === "banned" && action !== "reactivate") return null;
    return { status: nextStatus, ...(action === "suspend" ? { suspendedUntil: details.until } : {}), history: [...(Array.isArray(current.history) ? current.history : []), { action, reason, adminId, timestamp, previousStatus, newStatus: nextStatus }].slice(-100) };
  }
  function transitionAdminCancellation(record, reason, timestamp = new Date().toISOString()) {
    if (!record?.id || !String(reason || "").trim() || !["pending", "pending-therapist-approval", "approved-awaiting-payment", "confirmed", "proposed-time", "reschedule-proposed", "published"].includes(record.status)) return null;
    const paid = Boolean(record.paidAt || record.paymentStatus === "simulated-succeeded");
    return { ...record, status: paid ? "refund-requested" : "cancelled", cancellationInitiator: "admin", cancellationReason: String(reason).trim().slice(0, 500), cancelledAt: timestamp, updatedAt: timestamp, ...(paid ? { paymentStatus: "refund-pending-admin", refundPercent: null } : {}) };
  }
  function transitionAdminContent(record, action, adminId, reviewerReference = "", timestamp = new Date().toISOString()) {
    if (!record?.id || !["submit", "approve", "publish", "archive"].includes(action)) return null;
    if (action === "submit" && !["draft", "archived"].includes(record.status)) return null;
    if (action === "approve" && (record.status !== "pending-review" || record.requiresQualifiedReview && (!record.qualifiedReviewRecorded || !String(record.reviewerReference || "").trim()))) return null;
    if (action === "publish" && record.status !== "approved") return null;
    if (action === "archive" && !["approved", "published"].includes(record.status)) return null;
    const status = { submit: "pending-review", approve: "approved", publish: "published", archive: "archived" }[action];
    return { ...record, status, ...(action === "submit" ? { submittedAt: timestamp } : {}), ...(action === "approve" ? { approvedAt: timestamp, approvedBy: adminId, reviewStatus: record.requiresQualifiedReview ? "demo-qualified-review-recorded" : "not-required" } : {}), ...(action === "publish" ? { publishedAt: timestamp } : {}), ...(action === "archive" ? { archivedAt: timestamp } : {}) };
  }
  function saveRestriction(email, value) { if (!can("users.manage")) return false; const id = String(email || "").toLowerCase().trim(); if (!id || !value?.status) return false; const rows = restrictionRows(); rows[id] = value; return write(KEYS.restrictions, rows); }
  function assignRole(email, role) {
    if (!can("roles.manage") || !PERMISSIONS[role] || !String(email || "").includes("@")) return false;
    const id = email.toLowerCase().trim(), rows = read(KEYS.roles, {}), prior = rows[id], currentRole = roleFor(id);
    if (id === activeAccount()?.email) return false;
    const accounts = read("nafas.frontendDemoAccounts.v1", {});
    if (id !== "admin.demo@nafas.local" && accounts[id]?.role !== "admin") return false;
    if (currentRole === "super-admin" && role !== "super-admin" && Object.entries(rows).filter(([, value]) => value.role === "super-admin" && value.active !== false).length + (rows["admin.demo@nafas.local"] ? 0 : 1) <= 1) return false;
    rows[id] = { role, active: prior?.active !== false, updatedAt: new Date().toISOString(), updatedBy: activeAccount().email };
    if (!write(KEYS.roles, rows)) return false;
    recordAudit({ action: "admin.role.change", targetId: id, reason: `Assigned ${role}`, previousStatus: currentRole || "unassigned", newStatus: role }); return true;
  }
  function setAdminActive(email, active) {
    if (!can("roles.manage")) return false; const id = String(email || "").toLowerCase().trim(), rows = read(KEYS.roles, {}), role = rows[id]?.role || (id === "admin.demo@nafas.local" ? "super-admin" : null);
    if (!role) return false;
    const isActive = rows[id]?.active !== false;
    if (isActive === Boolean(active)) return false;
    if (!active && role === "super-admin" && Object.entries(rows).filter(([, value]) => value.role === "super-admin" && value.active !== false).length + (rows["admin.demo@nafas.local"] ? 0 : 1) <= 1) return false;
    rows[id] = { ...(rows[id] || { role }), active: Boolean(active), updatedAt: new Date().toISOString(), updatedBy: activeAccount().email };
    if (!write(KEYS.roles, rows)) return false;
    recordAudit({ action: active ? "admin.activate" : "admin.deactivate", targetId: id, reason: active ? "Administrator activated" : "Administrator deactivated", previousStatus: active ? "inactive" : "active", newStatus: active ? "active" : "inactive" }); return true;
  }
  function array(key) { const rows = read(key, []); return Array.isArray(rows) ? rows : []; }
  function dashboardSnapshot(now = Date.now()) {
    const accounts = read("nafas.frontendDemoAccounts.v1", {}), accountRows = Object.entries(accounts || {}), therapists = accountRows.filter(([, row]) => row?.role === "therapist"), personalCount = accountRows.filter(([, row]) => row?.role === "user").length, familyCount = accountRows.filter(([, row]) => row?.role === "family").length;
    const sessions = [...array("nafas.therapistBookings.v1").map(row => ({ ...row, _type: "Personal" })), ...array("nafas.familyConsultations.v1").map(row => ({ ...row, _type: "Family" })), ...array("nafas.publishedGroupSessions.v1").map(row => ({ ...row, _type: "Group" }))];
    const unique = new Map(); sessions.forEach(row => { if (row.id) unique.set(`${row._type}:${row.id}`, row); });
    const upcoming = [...unique.values()].filter(row => { const date = row.startsAt || `${row.proposedDate || row.date || ""}T${row.proposedTime || row.time || "00:00"}`; return ["confirmed", "published"].includes(row.status) && Date.parse(date) >= Number(now); }).length;
    const completed = [...unique.values()].filter(row => row.status === "completed").length;
    const transactions = array("nafas.therapistTransactions.v1"), revenue = transactions.reduce((sum, row) => { const rate = Number(row.commissionPercent), amount = Number(row.amountJod); return row.status === "completed" && Number.isFinite(rate) && rate >= 0 && rate <= 100 && Number.isFinite(amount) && row.commissionSnapshotConfigured === true ? sum + amount * rate / 100 : sum; }, 0);
    const alerts = array("nafas.therapistSafetyAlerts.v1"), reports = array("nafas.groupMisconductReports.v1"), tickets = array("nafas.supportTickets.v1"), payouts = array("nafas.therapistPayouts.v1"), connections = array("nafas.familyConnectionRequests.v1");
    let activeSubscriptions = 0;
    accountRows.forEach(([email, row]) => { if (["active-subscription", "cancelled-active"].includes(row?.subscription?.status) && Date.parse(row.subscription.periodEndsAt || "") > now) activeSubscriptions++; if (row?.role === "family") { const envelope = read(`nafas.family.v1:${email.toLowerCase()}:subscription`, null), subscription = envelope?.version === 1 ? envelope.data : envelope; if (subscription && ["active", "cancelled-active"].includes(subscription.status) && Date.parse(subscription.expiresAt || subscription.periodEndsAt || "") > now) activeSubscriptions++; } });
    return { personalUsers: personalCount, familyUsers: familyCount, therapists: therapists.length, approvedTherapists: therapists.filter(([, row]) => row.therapistApplication?.status === "approved").length, pendingApplications: therapists.filter(([, row]) => ["pending", "pending-review"].includes(row.therapistApplication?.status)).length, activeSubscriptions, upcomingSessions: upcoming, completedSessions: completed, platformRevenueJod: revenue, pendingRefunds: transactions.filter(row => ["refund-requested", "refund-pending-admin", "refund-exception-review"].includes(row.status)).length + array("nafas.familyConsultations.v1").filter(row => row.status === "refund-requested" && !transactions.some(tx => tx.bookingId === row.id)).length, pendingPayouts: payouts.filter(row => ["pending", "eligible", "processing"].includes(row.status)).length, openAlerts: alerts.filter(row => !["resolved", "closed"].includes(row.status)).length, pendingReports: reports.filter(row => !["resolved", "dismissed"].includes(row.status)).length, pendingTickets: tickets.filter(row => ["open", "in-progress", "awaiting-user-response"].includes(row.status)).length, pendingFamilyRequests: connections.filter(row => row.status === "pending").length };
  }
  function normalizePriceConfig(values) { const result = {}; for (const [key, value] of Object.entries(values || {})) { if (value === "" || value == null) { result[key] = null; continue; } const amount = Number(value); if (!Number.isFinite(amount) || amount <= 0 || amount > 9999) return null; result[key] = Math.round(amount * 100) / 100; } return Object.values(result).some(value => value !== null) ? result : null; }
  function financialSummary(rows) { const seen = new Set(); let gross = 0, refunds = 0, commission = 0, therapist = 0; (Array.isArray(rows) ? rows : []).forEach(row => { if (!row?.id || seen.has(row.id) || row.status !== "completed") return; seen.add(row.id); const amount = Number(row.amountJod); if (!Number.isFinite(amount) || amount < 0) return; const refund = row.refundDecision === "approved" ? Math.max(0, Math.min(amount, Number(row.refundAmountJod) || 0)) : 0; gross += amount; refunds += refund; const rate = Number(row.commissionPercent); if (row.commissionSnapshotConfigured === true && Number.isFinite(rate) && rate >= 0 && rate <= 100) { const fee = Math.round((amount - refund) * rate) / 100; commission += fee; therapist += amount - refund - fee; } }); return { gross: Math.round(gross * 100) / 100, refunds: Math.round(refunds * 100) / 100, commission: Math.round(commission * 100) / 100, therapist: Math.round(therapist * 100) / 100, uniqueCount: seen.size }; }
  function preferenceKey(email = activeAccount()?.email) { return `nafas.admin.v1:${String(email || "").toLowerCase().trim()}:preferences`; }
  function profilePreferences(email = activeAccount()?.email) { return read(preferenceKey(email), {}); }
  function saveProfilePreferences(email, value) { const active = activeAccount(), id = String(email || "").toLowerCase().trim(); if (!active || active.email !== id || !value || typeof value !== "object") return false; const safe = { displayName: String(value.displayName || "").trim().slice(0, 80), language: value.language === "en" ? "en" : "ar", notifications: value.notifications !== false, updatedAt: new Date().toISOString() }; return write(preferenceKey(id), safe); }
  window.NafasAdminState = { keys: KEYS, permissions: PERMISSIONS, read, write, activeAccount, roleFor, can, recordAudit, auditRows, notify, notifications, markNotificationRead, restrictionRows, transitionRestriction, transitionAdminCancellation, transitionAdminContent, saveRestriction, assignRole, setAdminActive, dashboardSnapshot, normalizePriceConfig, financialSummary, routeForPage, preferenceKey, profilePreferences, saveProfilePreferences };
})();
