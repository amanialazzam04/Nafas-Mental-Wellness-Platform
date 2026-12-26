"use strict";
document.documentElement.dataset.adminPage = "user-management";
document.addEventListener("DOMContentLoaded", function () {
  const state = window.NafasAdminState, list = document.getElementById("user-record-list"), search = document.getElementById("user-search"), roleFilter = document.getElementById("user-role-filter"), statusFilter = document.getElementById("user-status-filter"), subscriptionFilter = document.getElementById("user-subscription-filter"), dialog = document.getElementById("user-action-dialog"), form = document.getElementById("user-action-form"), reason = document.getElementById("user-action-reason"), until = document.getElementById("user-suspension-end"), title = document.getElementById("user-action-title"), accountLabel = document.getElementById("user-action-account"), dateField = document.getElementById("suspension-end-field"), appealList = document.getElementById("user-appeal-list");
  if (!state?.can("users.view")) return;
  let pendingAction = null;
  const roleLabels = { user: "Personal User", family: "Family Member" };
  function accounts() { const rows = state.read("nafas.frontendDemoAccounts.v1", {}); return rows && typeof rows === "object" && !Array.isArray(rows) ? Object.entries(rows).filter(([, account]) => ["user", "family"].includes(account?.role)) : []; }
  function restriction(email) { return state.restrictionRows()[email.toLowerCase()] || { status: "active", history: [] }; }
  function subscription(email, account) {
    const embedded = account.subscription;
    if (embedded) { const active = ["active-subscription", "cancelled-active"].includes(embedded.status) && Date.parse(embedded.periodEndsAt || "") > Date.now(); return active ? "active" : "expired"; }
    const key = `nafas.family.v1:${email.toLowerCase()}:subscription`, envelope = state.read(key, null), data = envelope?.version === 1 ? envelope.data : envelope;
    if (data) return ["active", "cancelled-active"].includes(data.status) && Date.parse(data.expiresAt || data.periodEndsAt || "") > Date.now() ? "active" : "expired";
    return "unknown";
  }
  function actionButton(label, email, action) { const button = document.createElement("button"); button.type = "button"; button.className = "secondary-button"; button.textContent = label; button.addEventListener("click", () => openAction(email, action)); return button; }
  function openAction(email, action) { pendingAction = { email, action }; reason.value = ""; until.value = ""; title.textContent = ({ suspend: "Temporarily suspend account", ban: "Permanently ban account", reactivate: "Reactivate account" })[action]; accountLabel.textContent = email; dateField.hidden = action !== "suspend"; until.required = action === "suspend"; dialog.showModal(); }
  function renderAppeals() {
    appealList.replaceChildren(); const appeals = state.read("nafas.accountAppeals.v1", []), pending = Array.isArray(appeals) ? appeals.filter(row => row.status === "pending") : [];
    if (!pending.length) { const empty = document.createElement("div"); empty.className = "empty-state"; empty.textContent = "No pending account appeals."; appealList.append(empty); return; }
    pending.forEach(appeal => {
      const card = document.createElement("article"), detail = document.createElement("p"); card.className = "admin-record-card"; detail.textContent = `${appeal.email} · ${appeal.createdAt || "Date not recorded"} · ${appeal.message || "Appeal submitted"}`; card.append(detail);
      if (state.can("users.appeals")) [["accepted", "Accept appeal"], ["declined", "Decline appeal"]].forEach(([outcome, label]) => {
        const action = document.createElement("button"); action.type = "button"; action.className = outcome === "accepted" ? "primary-button" : "secondary-button"; action.textContent = label;
        action.addEventListener("click", () => { const reason = window.prompt("Document the appeal decision (required)"); if (!String(reason || "").trim() || !confirm(`${label} for ${appeal.email}?`)) return; const all = state.read("nafas.accountAppeals.v1", []), index = all.findIndex(row => row.id === appeal.id && row.status === "pending"); if (index < 0) return; const timestamp = new Date().toISOString(); all[index] = { ...all[index], status: outcome, decisionReason: reason.trim().slice(0, 500), reviewedAt: timestamp, reviewedBy: state.activeAccount().email }; if (!state.write("nafas.accountAppeals.v1", all)) return;
          if (outcome === "accepted") { const restrictionRecord = restriction(appeal.email), next = state.transitionRestriction(restrictionRecord, "reactivate", { reason: `Appeal accepted: ${reason.trim()}` }, timestamp, state.activeAccount().email); if (next) state.saveRestriction(appeal.email, next); }
          state.recordAudit({ action: `account.appeal.${outcome}`, targetId: appeal.id, reason: reason.trim(), previousStatus: "pending", newStatus: outcome }); renderAppeals();
        }); card.append(action);
      }); appealList.append(card);
    });
  }  function render() {
    const query = search.value.trim().toLowerCase(), role = roleFilter.value, status = statusFilter.value, plan = subscriptionFilter.value;
    const rows = accounts().filter(([email, account]) => { const stateValue = restriction(email).status, planValue = subscription(email, account); return (role === "all" || account.role === role) && (status === "all" || stateValue === status) && (plan === "all" || planValue === plan) && (!query || email.toLowerCase().includes(query) || String(account.name || account.displayName || "").toLowerCase().includes(query)); }).sort(([a], [b]) => a.localeCompare(b));
    list.replaceChildren();
    if (!rows.length) { const empty = document.createElement("div"); empty.className = "empty-state"; empty.innerHTML = "<h3>No accounts match these filters</h3><p>Registered Personal and Family demo accounts appear here. Predefined demo accounts may not have a stored registration record.</p>"; list.append(empty); }
    rows.forEach(([email, account]) => {
      const record = restriction(email), subStatus = subscription(email, account), card = document.createElement("article"), heading = document.createElement("h3"), address = document.createElement("p"), metadata = document.createElement("p"), controls = document.createElement("div");
      card.className = "admin-record-card"; heading.textContent = account.name || account.displayName || "Demo account"; address.textContent = email; metadata.textContent = `${roleLabels[account.role]} · ${record.status === "suspended" ? `Temporarily Suspended until ${record.suspendedUntil}` : record.status === "banned" ? "Permanently Banned" : "Active"} · Subscription: ${subStatus} · Registered ${account.createdAt || account.registeredAt || "date unavailable"}`; controls.className = "form-actions"; card.append(heading, address, metadata);
      if (state.can("users.manage")) { if (record.status === "active") { controls.append(actionButton("Suspend account", email, "suspend"), actionButton("Permanently ban", email, "ban")); } else controls.append(actionButton("Reactivate account", email, "reactivate")); card.append(controls); }
      const history = record.history?.length ? record.history.at(-1) : null; if (history) { const last = document.createElement("p"); last.textContent = `Latest Admin action: ${history.action} by ${history.adminId} · ${history.reason}`; card.append(last); } list.append(card);
    });
    renderAppeals();
  }
  form.addEventListener("submit", event => {
    event.preventDefault(); if (!pendingAction || !state.can("users.manage")) return;
    const { email, action } = pendingAction, text = reason.value.trim(); if (!text || (action === "suspend" && (!until.value || Date.parse(`${until.value}T23:59:59`) <= Date.now()))) return;
    if (!confirm(`${action === "ban" ? "Permanently ban" : action === "suspend" ? "Temporarily suspend" : "Reactivate"} ${email}? This action will be recorded.`)) return;
    const current = restriction(email), next = state.transitionRestriction(current, action, { reason: text, until: until.value }, new Date().toISOString(), state.activeAccount().email); if (!next || !state.saveRestriction(email, next)) return;
    const history = next.history.at(-1); state.recordAudit({ action: `account.${action}`, targetId: email, reason: text, previousStatus: history.previousStatus, newStatus: history.newStatus });
    const noticesKey = `nafas.adminUserNotices.v1:${email.toLowerCase()}`, notices = state.read(noticesKey, []); notices.push({ id: `account-${Date.now()}`, type: "account-status", status: next.status, reason: text, until: next.suspendedUntil || null, createdAt: history.timestamp, appealAvailable: true }); state.write(noticesKey, notices.slice(-100));
    dialog.close(); pendingAction = null; render();
  });
  document.getElementById("user-action-cancel").addEventListener("click", () => dialog.close());
  [search, roleFilter, statusFilter, subscriptionFilter].forEach(input => input.addEventListener(input === search ? "input" : "change", render));
  window.addEventListener("storage", event => { if (["nafas.frontendDemoAccounts.v1", state.keys.restrictions, "nafas.accountAppeals.v1"].includes(event.key)) render(); }); render();
});
