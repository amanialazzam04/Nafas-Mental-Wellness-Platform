"use strict";
document.documentElement.dataset.adminPage = "safety-alerts";
document.addEventListener("DOMContentLoaded", () => {
  const A = window.NafasAdminState;
  const active = (() => { try { return JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (_) { return null; } })();
  if (active?.role !== "admin" || !A?.can("safety.manage")) return;
  const $ = id => document.getElementById(id), connectionSelect = $("safety-notification-connection"), notificationForm = $("safety-notification-form"), notificationMessage = $("safety-notification-message"), notificationFeedback = $("safety-notification-feedback");
  const caseForm = $("therapist-safety-case-form"), relationshipSelect = $("therapist-safety-case-link"), caseSummary = $("therapist-safety-case-summary"), caseFeedback = $("therapist-safety-case-feedback"), caseList = $("therapist-safety-case-list");
  const read = key => { try { const value = JSON.parse(localStorage.getItem(key) || "[]"); return Array.isArray(value) ? value : []; } catch (_) { return []; } };
  const node = (tag, text) => { const value = document.createElement(tag); if (text) value.textContent = text; return value; };
  function familyEligible() { return read("nafas.familyConnectionRequests.v1").filter(item => item.status === "accepted" && item.trustedContact?.status === "accepted" && item.trustedContact?.alertsEnabled === true); }
  function populateFamilyConnections() { if (!connectionSelect) return; const prior = connectionSelect.value; connectionSelect.replaceChildren(new Option("Choose an eligible connection", "")); familyEligible().forEach(item => connectionSelect.add(new Option(`${item.familyName || "Family"} · ${item.familyEmail}`, item.id))); if ([...connectionSelect.options].some(option => option.value === prior)) connectionSelect.value = prior; }
  notificationForm?.addEventListener("submit", event => {
    event.preventDefault(); if (!notificationForm.reportValidity()) return;
    const connection = familyEligible().find(item => item.id === connectionSelect.value);
    if (!connection) { notificationFeedback.textContent = "No eligible consented connection was selected."; populateFamilyConnections(); return; }
    const notifications = read("nafas.familySafetyNotifications.v1");
    const notice = { id: `safety-demo-${connection.id}-${Date.now().toString(36)}`, connectionId: connection.id, familyEmail: connection.familyEmail, message: notificationMessage.value.trim().slice(0, 240), createdAt: new Date().toISOString(), simulated: true };
    if (notifications.some(row => row.connectionId === connection.id && row.message === notice.message)) { notificationFeedback.textContent = "This demo update already exists for the selected connection."; return; }
    notifications.push(notice);
    try { localStorage.setItem("nafas.familySafetyNotifications.v1", JSON.stringify(notifications.slice(-100))); A.recordAudit({ action: "safety.trusted-contact-notification", targetId: connection.id, reason: "Consent rechecked before local mock notification" }, { timestamp: notice.createdAt }); notificationFeedback.textContent = "Local demo notification created for this explicitly consented Family connection. It was not sent externally."; notificationMessage.value = ""; }
    catch (_) { notificationFeedback.textContent = "Could not save the demo notification."; }
  });
  function eligibleRelationships() {
    const accounts = (() => { try { return JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) { return {}; } })(), rows = [];
    const approved = email => { const account = accounts[email]; return account?.role === "therapist" && (email === "therapist.demo@nafas.local" || account.therapistApplication?.status === "approved"); };
    read("nafas.therapistAssignments.v1").filter(row => row?.status === "assigned" && approved(row.therapistEmail) && row.personalEmail).forEach(row => rows.push({ key: `assignment:${row.id}`, therapistEmail: row.therapistEmail, personalEmail: row.personalEmail, clientName: row.personalName || row.personalEmail }));
    read("nafas.therapistBookings.v1").filter(row => row?.kind === "individual" && ["confirmed", "completed"].includes(row.status) && row.personalEmail && approved(row.therapistEmail)).forEach(row => rows.push({ key: `booking:${row.id}`, therapistEmail: row.therapistEmail, personalEmail: row.personalEmail, clientName: row.personalName || row.personalEmail }));
    return rows;
  }
  function populateRelationships() {
    if (!relationshipSelect) return;
    const prior = relationshipSelect.value, rows = eligibleRelationships(); relationshipSelect.replaceChildren(new Option("Choose an eligible relationship", ""));
    rows.forEach(row => relationshipSelect.add(new Option(`${row.clientName} · ${row.therapistEmail}`, row.key)));
    if ([...relationshipSelect.options].some(option => option.value === prior)) relationshipSelect.value = prior;
  }
  function renderCases() {
    if (!caseList) return;
    const cases = read("nafas.therapistSafetyAlerts.v1"); caseList.replaceChildren();
    if (!cases.length) { caseList.append(node("p", "No assigned therapist follow-ups or escalations.")); return; }
    cases.slice().reverse().forEach(item => {
      const caseStatus = item.adminCaseStatus || "assigned", card = node("article"), heading = node("h3", `${item.clientName || item.personalEmail} · ${caseStatus}`), summary = node("p", item.summary || "No summary provided."), adminState = node("p", `Therapist follow-up: ${item.status || "open"}. Administrative status does not represent the person's risk status.`);
      card.append(heading, node("p", `Assigned therapist: ${item.therapistEmail}`), summary, adminState);
      (item.adminEvents || []).forEach(event => card.append(node("p", `Admin history: ${event.action} · ${event.adminId || "Admin"} · ${event.reason || ""} · ${event.at || ""}`)));
      const status = document.createElement("select"); [["new","New"],["triage","Triage"],["assigned","Assigned"],["in-progress","In Progress"],["escalated","Escalated"],["resolved","Resolved"],["closed","Closed"]].forEach(([value,label])=>status.add(new Option(label,value))); status.value = caseStatus; const update = node("button", "Update Admin case status"); update.type = "button"; update.addEventListener("click", () => { const reason = prompt("Document this administrative safety action"); if (!reason?.trim() || !confirm(`Update Admin case status to ${status.value}? This does not establish that risk has ended.`)) return; updateAdminStatus(item.id, status.value, reason.trim()); }); card.append(status, update);
      caseList.append(card);
    });
  }
  function updateAdminStatus(id, adminCaseStatus, reason) {
    const cases = read("nafas.therapistSafetyAlerts.v1"), current = cases.find(item => item.id === id); if (!current) return;
    const previous = current.adminCaseStatus || "assigned", timestamp = new Date().toISOString(), event = { action: "admin-case-status", adminId: active.email, from: previous, to: adminCaseStatus, reason, at: timestamp };
    const updated = cases.map(item => item.id === id ? { ...item, adminCaseStatus, adminAssignedTo: active.email, adminUpdatedAt: timestamp, adminEvents: [...(item.adminEvents || []), event] } : item);
    try { localStorage.setItem("nafas.therapistSafetyAlerts.v1", JSON.stringify(updated)); A.recordAudit({ action: "safety.case.status", targetId: id, reason, previousStatus: previous, newStatus: adminCaseStatus }, { timestamp }); renderCases(); } catch (_) {}
  }
  caseForm?.addEventListener("submit", event => {
    event.preventDefault(); if (!caseForm.reportValidity()) return;
    const relationship = eligibleRelationships().find(row => row.key === relationshipSelect.value);
    if (!relationship || !window.NafasTherapistState?.canAssignAlert(relationship.therapistEmail, relationship.personalEmail, read("nafas.therapistAssignments.v1"), read("nafas.therapistBookings.v1"))) { caseFeedback.textContent = "Choose an existing assigned or confirmed individual relationship."; populateRelationships(); return; }
    const cases = read("nafas.therapistSafetyAlerts.v1"), now = new Date().toISOString();
    const record = { id: `therapist-alert-${Date.now().toString(36)}`, therapistEmail: relationship.therapistEmail, personalEmail: relationship.personalEmail, clientName: relationship.clientName, summary: caseSummary.value.trim().slice(0, 500), status: "assigned", adminCaseStatus: "assigned", adminAssignedTo: active.email, createdAt: now, updatedAt: now, events: [{ action: "admin-assigned", at: now }], adminEvents: [{ action: "admin-assigned", adminId: active.email, reason: "Authorized therapist follow-up assigned", at: now }], demo: true };
    try { localStorage.setItem("nafas.therapistSafetyAlerts.v1", JSON.stringify([...cases, record].slice(-200))); A.recordAudit({ action: "safety.case.assign-therapist", targetId: record.id, reason: "Authorized therapist follow-up assigned", newStatus: "assigned" }, { timestamp: now }); caseFeedback.textContent = "A fictional follow-up was assigned to the authorized therapist. No Family notification was sent."; caseForm.reset(); renderCases(); }
    catch (_) { caseFeedback.textContent = "Could not save the local follow-up assignment."; }
  });
  window.addEventListener("storage", event => { if (event.key === "nafas.familyConnectionRequests.v1") populateFamilyConnections(); if (["nafas.therapistSafetyAlerts.v1", "nafas.therapistAssignments.v1", "nafas.therapistBookings.v1", "nafas.frontendDemoAccounts.v1"].includes(event.key)) { populateRelationships(); renderCases(); } });
  populateFamilyConnections(); populateRelationships(); renderCases();
});
