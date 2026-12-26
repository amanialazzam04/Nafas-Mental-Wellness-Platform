"use strict";
document.documentElement.dataset.familyPage = "my-loved-ones";
document.addEventListener("DOMContentLoaded", function () {
  const state = window.NafasFamilyState;
  const active = state?.activeAccount();
  const form = document.getElementById("connection-form");
  const feedback = document.getElementById("connection-feedback");
  const requestsNode = document.getElementById("family-request-list");
  const connectedNode = document.getElementById("family-connected-list");
  if (!state || !active || active.role !== "family" || !requestsNode || !connectedNode) return;
  function node(tag, text, className) { const el = document.createElement(tag); if (text) el.textContent = text; if (className) el.className = className; return el; }
  function readRequests() { const value = state.readShared("connections", []); return Array.isArray(value) ? value : []; }
  function isActiveSubscription() { return state.isSubscriptionActive(state.read("subscription", null)); }
  function acceptPersonalInvite(request) {
    if (!isActiveSubscription()) { feedback.textContent = "An active Family Subscription is required before this invitation can become a connection. It remains pending."; return; }
    const all = readRequests(), current = all.find(item => item.id === request.id);
    if (!current || current.status !== "pending") return;
    current.familyEmail = active.email; current.familyName = active.displayName || "Family supporter";
    current.targetEmail = current.ownerEmail; current.targetName = current.ownerName || "Personal User";
    current.status = "accepted"; current.acceptedAt = new Date().toISOString();
    current.permissions = { mood: false, activities: false, safetyAlerts: false, supportMessages: false };
    if (state.writeShared("connections", all)) { feedback.textContent = "Connection accepted. All optional permissions remain off."; render(); }
  }
  function render() {
    let all = readRequests();
    const subscriptionActive = isActiveSubscription();
    if (subscriptionActive) {
      let changed = false;
      all.forEach(item => {
        if (item?.familyEmail === active.email && item.status === "accepted-awaiting-subscription") {
          item.status = "accepted"; item.activatedAt = new Date().toISOString();
          item.permissions = { mood: false, activities: false, safetyAlerts: false, supportMessages: false };
          changed = true;
        }
      });
      if (changed) state.writeShared("connections", all);
    }
    const outgoing = all.filter(item => item && item.familyEmail === active.email);
    const incoming = all.filter(item => item && item.origin === "personal" && item.contactEmail === active.email && ["pending", "accepted-awaiting-subscription"].includes(item.status));
    const connected = outgoing.filter(item => item.status === "accepted").concat(all.filter(item => item?.origin === "personal" && item.contactEmail === active.email && item.status === "accepted"));
    connectedNode.replaceChildren(); requestsNode.replaceChildren();
    if (!connected.length) {
      const empty = node("div", "", "empty-state"); empty.append(node("h3", "No loved ones connected yet"), node("p", "You can use all general Family resources without connecting. New connections require an active Family Subscription and the Personal User's consent.")); connectedNode.append(empty);
    }
    connected.forEach(connection => {
      const card = node("article", "", "permission-row");
      card.append(node("strong", connection.targetName || connection.contactName || "Connected Personal User"), node("span", "Connected"));
      const permissions = connection.permissions || {};
      const safetyAllowed = connection.trustedContact?.status === "accepted" && connection.trustedContact?.alertsEnabled === true;
      card.append(node("p", `Wellness: ${permissions.mood || permissions.activities ? "shared" : "off"} · Safety alerts: ${safetyAllowed ? "authorized" : "off"} · Support messages: ${permissions.supportMessages ? "allowed" : "off"}`));
      const manage = node("a", "Manage permissions in the Personal Portal"); manage.href = "/Personal/Profile#family-connections"; card.append(manage);
      const disconnect = node("button", "Disconnect", "secondary-button"); disconnect.type = "button"; disconnect.addEventListener("click", () => {
        if (!window.confirm("Disconnect this person? Future sharing and support messages will stop.")) return;
        const items = readRequests(), current = items.find(item => item.id === connection.id); if (!current) return;
        current.status = "revoked"; current.permissions = { mood: false, activities: false, safetyAlerts: false, supportMessages: false }; current.trustedContact = { status: "revoked", consentGranted: false };
        state.writeShared("connections", items); render();
      }); card.append(disconnect); connectedNode.append(card);
    });
    incoming.forEach(request => {
      const card = node("article", "", "permission-row");
      card.append(node("strong", request.contactName || "Personal User"), node("span", request.status === "accepted-awaiting-subscription" ? "Awaiting Family Subscription" : "Invitation received"));
      card.append(node("p", "Email invitation only. No details are shared unless you accept and the Family Subscription requirement is met."));
      const accept = node("button", isActiveSubscription() ? "Accept invitation" : "Subscription required to accept", "primary-button"); accept.type = "button"; accept.disabled = !isActiveSubscription(); accept.addEventListener("click", () => acceptPersonalInvite(request)); card.append(accept);
      const decline = node("button", "Decline", "secondary-button"); decline.type = "button"; decline.addEventListener("click", () => { const items = readRequests(), current = items.find(item => item.id === request.id); if (!current) return; current.status = "rejected"; state.writeShared("connections", items); render(); }); card.append(decline); requestsNode.append(card);
    });
    outgoing.forEach(request => {
      const card = node("article", "", "permission-row"); card.append(node("strong", request.targetName || request.targetEmail), node("span", request.status === "accepted-awaiting-subscription" ? "Accepted · subscription required" : request.status === "accepted" ? "Connected" : request.status)); requestsNode.append(card);
    });
    if (!incoming.length && !outgoing.length) { const empty = node("div", "", "empty-state compact-empty"); empty.append(node("h3", "No invitations yet"), node("p", "Email invitations will appear here when available.")); requestsNode.append(empty); }
  }
  form?.addEventListener("submit", function (event) {
    event.preventDefault(); if (!form.reportValidity()) return;
    const name = document.getElementById("connection-name").value.trim();
    const email = document.getElementById("connection-email").value.trim().toLowerCase();
    if (email === active.email) { feedback.textContent = "You cannot invite your own account."; return; }
    const all = readRequests();
    if (all.some(item => item && ["pending", "accepted", "accepted-awaiting-subscription"].includes(item.status) && ((item.familyEmail === active.email && item.targetEmail === email) || (item.origin === "personal" && item.ownerEmail === email && item.contactEmail === active.email)))) { feedback.textContent = "An invitation or connection for this account already exists."; return; }
    const invitation = { id: `fc-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`, origin: "family", familyEmail: active.email, familyName: active.displayName || "Family supporter", targetEmail: email, targetName: name, status: "pending", createdAt: new Date().toISOString(), permissions: { mood: false, activities: false, safetyAlerts: false, supportMessages: false } };
    if (!state.writeShared("connections", [...all, invitation])) { feedback.textContent = "Browser storage is unavailable; the invitation was not saved."; return; }
    form.reset(); feedback.textContent = "Demo invitation saved in this browser. No email was sent. The Personal User must accept; a Family Subscription is required to activate the connection."; render();
  });
  window.addEventListener("storage", event => { if (Object.values(state.sharedKeys).includes(event.key)) render(); });
  render();
});
