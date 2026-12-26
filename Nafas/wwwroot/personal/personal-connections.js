"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const manager = document.getElementById("family-connection-manager");
  const inviteForm = document.getElementById("support-invite-form");
  const inviteFeedback = document.getElementById("support-invite-feedback");
  const sharing = window.NafasSharing;
  if (!manager || !sharing) return;

  const user = sharing.activeUser();
  const make = function (tag, value) {
    const element = document.createElement(tag);
    if (value !== undefined) element.textContent = value;
    return element;
  };
  const button = function (label, className, action) {
    const element = make("button", label);
    element.type = "button";
    element.className = className || "";
    element.addEventListener("click", action);
    return element;
  };
  const personHeading = function (request) {
    const personName = request.origin === "personal" ? request.contactName : request.familyName;
    const heading = make("h3", personName || (request.origin === "personal" ? "Trusted person" : "Family member"));
    if (personName) heading.dataset.i18nIgnore = "";
    return heading;
  };
  const statusLabel = function (status) {
    return ({ pending: "Pending", accepted: "Accepted", rejected: "Rejected", cancelled: "Removed", revoked: "Removed" })[status] || "Pending";
  };
  const writeChange = function (request, successMessage) {
    const all = sharing.readRequests();
    const index = all.findIndex(function (entry) { return entry.id === request.id; });
    if (index < 0) {
      if (inviteFeedback) inviteFeedback.textContent = "Browser storage is unavailable; your changes were not saved.";
      return false;
    }
    all[index] = request;
    if (!sharing.writeRequests(all)) {
      if (inviteFeedback) inviteFeedback.textContent = "Browser storage is unavailable; your changes were not saved.";
      return false;
    }
    sharing.syncUser(user.email);
    if (inviteFeedback) inviteFeedback.textContent = successMessage;
    render();
    return true;
  };
  function renderSection(title, items, emptyText) {
    const heading = make("h3", title);
    heading.className = "support-network-section-title";
    manager.append(heading);
    if (!items.length) {
      const empty = make("p", emptyText);
      empty.className = "support-network-empty";
      manager.append(empty);
    }
  }
  function requestFromFamilyCard(request) {
    const card = make("article", "");
    card.className = "family-share-card";
    const heading = make("div", "");
    heading.className = "support-contact-heading";
    heading.append(personHeading(request));
    const status = make("span", statusLabel(request.status));
    status.className = "support-network-status";
    heading.append(status);
    card.append(heading);
    const meta = make("p", request.familyEmail);
    meta.className = "support-contact-meta";
    meta.dataset.i18nIgnore = "";
    card.append(meta, make("p", "This Family member asked to connect. Nothing is shared unless you accept and choose permissions."));

    const wellness = make("div", "");
    wellness.className = "support-permission-group";
    wellness.append(make("h4", "Wellness Sharing"));
    const moodLabel = make("label", ""); moodLabel.className = "family-share-choice";
    const mood = make("input", ""); mood.type = "checkbox"; mood.checked = false;
    moodLabel.append(mood, make("span", "Share the weekly mood summary (last 7 days)."));
    const activityLabel = make("label", ""); activityLabel.className = "family-share-choice";
    const activities = make("input", ""); activities.type = "checkbox"; activities.checked = false;
    activityLabel.append(activities, make("span", "Share the daily wellness activity completion count."));
    wellness.append(moodLabel, activityLabel, make("p", "Journal entries, AI conversations, attachments, and therapist session details are never included."));
    wellness.lastChild.className = "support-permission-note";
    card.append(wellness);
    const actions = make("div", ""); actions.className = "family-share-actions";
    actions.append(button("Accept connection", "primary-button", function () {
      const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
      if (!current) return;
      const familyEmail = String(current.familyEmail || "").trim().toLowerCase();
      let familySubscription = null;
      try { familySubscription = JSON.parse(localStorage.getItem("nafas.family.v1:" + familyEmail + ":subscription") || "null"); } catch (_) {}
      const end = Date.parse(familySubscription?.expiresAt || familySubscription?.periodEndsAt || "");
      const subscriptionActive = ["active", "cancelled-active"].includes(familySubscription?.status) && Number.isFinite(end) && end > Date.now();
      current.status = subscriptionActive ? "accepted" : "accepted-awaiting-subscription";
      current.acceptedAt = new Date().toISOString();
      current.permissions = subscriptionActive ? { mood: mood.checked, activities: activities.checked, sessionStatus: false, safetyAlerts: false, supportMessages: false } : { mood: false, activities: false, sessionStatus: false, safetyAlerts: false, supportMessages: false };
      current.trustedContact = current.trustedContact || { status: "off", consentGranted: false };
      writeChange(current, subscriptionActive ? "Connection accepted. Optional permissions remain off unless selected." : "Invitation accepted. The connection will activate after the Family User subscribes; nothing is shared yet.");
    }));
    actions.append(button("Reject", "", function () {
      if (!window.confirm(window.NafasPersonalI18n?.t("Reject this connection request?") || "Reject this connection request?")) return;
      const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
      if (!current) return;
      current.status = "rejected"; current.permissions = { mood: false, activities: false, sessionStatus: false };
      current.trustedContact = { status: "revoked", consentGranted: false };
      writeChange(current, "Request declined. No information was shared.");
    }));
    card.append(actions);
    return card;
  }
  function acceptedCard(request) {
    const ownInvite = request.origin === "personal";
    const card = make("article", ""); card.className = "family-share-card";
    const heading = make("div", ""); heading.className = "support-contact-heading";
    heading.append(personHeading(request));
    const state = make("span", "Accepted"); state.className = "support-network-status"; heading.append(state);
    card.append(heading);
    const email = ownInvite ? request.contactEmail : request.familyEmail;
    const meta = make("p", email || ""); meta.className = "support-contact-meta"; meta.dataset.i18nIgnore = "";
    const relation = make("span", ownInvite ? ({ family: "Family member", friend: "Friend", trusted: "Other trusted person" })[request.contactType] || "Trusted person" : "Family member");
    relation.className = "support-contact-meta";
    card.append(meta, relation);

    const wellness = make("div", ""); wellness.className = "support-permission-group";
    wellness.append(make("h4", "Wellness Sharing"));
    const moodLabel = make("label", ""); moodLabel.className = "family-share-choice";
    const mood = make("input", ""); mood.type = "checkbox"; mood.checked = Boolean(request.permissions && request.permissions.mood);
    moodLabel.append(mood, make("span", "Share the weekly mood summary (last 7 days)."));
    const activityLabel = make("label", ""); activityLabel.className = "family-share-choice";
    const activities = make("input", ""); activities.type = "checkbox"; activities.checked = Boolean(request.permissions && request.permissions.activities);
    activityLabel.append(activities, make("span", "Share the daily wellness activity completion count."));
    wellness.append(moodLabel, activityLabel);
    const privateNote = make("p", "Journal entries, AI conversations, private attachments, and therapist session details stay private.");
    privateNote.className = "support-permission-note";
    wellness.append(privateNote);
    const savePermissions = button("Save wellness permissions", "primary-button", function () {
      const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
      if (!current || current.status !== "accepted") return;
      current.permissions = { mood: mood.checked, activities: activities.checked, sessionStatus: false };
      writeChange(current, mood.checked || activities.checked ? "Wellness permissions saved in this browser." : "Wellness sharing is off. No wellness updates are shared.");
    });
    const wellnessActions = make("div", ""); wellnessActions.className = "family-share-actions"; wellnessActions.append(savePermissions);
    wellness.append(wellnessActions);
    card.append(wellness);

    const supportGroup = make("div", ""); supportGroup.className = "support-permission-group";
    supportGroup.append(make("h4", "Support Messages"));
    const supportLabel = make("label", ""); supportLabel.className = "family-share-choice";
    const supportMessages = make("input", ""); supportMessages.type = "checkbox"; supportMessages.checked = Boolean(request.permissions?.supportMessages);
    supportLabel.append(supportMessages, make("span", "Allow this connection to send predefined supportive notes (no direct chat)."));
    supportGroup.append(supportLabel);
    supportGroup.append(button("Save support-message permission", "primary-button", function () {
      const all = sharing.readRequests(), current = all.find(item => item.id === request.id);
      if (!current || current.status !== "accepted") return;
      current.permissions = { ...(current.permissions || {}), supportMessages: supportMessages.checked };
      writeChange(current, supportMessages.checked ? "Support messages enabled for this connection." : "Support messages disabled for this connection.");
    }));
    card.append(supportGroup);

    const trusted = request.trustedContact || { status: "off", consentGranted: false };
    const safetyGroup = make("div", ""); safetyGroup.className = "support-permission-group";
    safetyGroup.append(make("h4", "Trusted Safety Contact"));
    safetyGroup.append(make("p", "This consent is separate from wellness sharing. No safety monitoring or notifications are active; real alerts require a secure backend and an approved escalation policy."));
    safetyGroup.lastChild.className = "support-permission-note";
    const roleState = trusted.status || "off";
    const stateCopy = ({ off: "Not nominated", pending: "Pending contact consent", accepted: "Accepted by contact (demo)", rejected: "Rejected by contact", revoked: "Revoked" })[roleState] || "Not nominated";
    const trustedStatus = make("span", stateCopy); trustedStatus.className = "support-network-status"; safetyGroup.append(trustedStatus);
    const alertLabel = make("label", ""); alertLabel.className = "family-share-choice";
    const alerts = make("input", ""); alerts.type = "checkbox"; alerts.checked = Boolean(trusted.alertsEnabled); alerts.disabled = roleState !== "accepted";
    alertLabel.append(alerts, make("span", "Allow safety-alert sharing with this accepted trusted contact (demo only; no alerts are sent)."));
    safetyGroup.append(alertLabel);
    alerts.addEventListener("change", function () {
      const all = sharing.readRequests(), current = all.find(item => item.id === request.id);
      if (!current || current.status !== "accepted" || current.trustedContact?.status !== "accepted") { alerts.checked = false; return; }
      current.trustedContact.alertsEnabled = alerts.checked;
      current.trustedContact.alertsUpdatedAt = new Date().toISOString();
      writeChange(current, alerts.checked ? "Safety-alert sharing consent saved. No notifications are sent in this demo." : "Safety-alert sharing is off.");
    });
    const safetyActions = make("div", ""); safetyActions.className = "family-share-actions";
    if (roleState === "pending") {
      safetyActions.append(button("Demo: record contact acceptance", "primary-button", function () {
        if (!window.confirm(window.NafasPersonalI18n?.t("Confirm that the contact explicitly accepted this trusted-contact role? This is a local demo only.") || "Confirm that the contact explicitly accepted this trusted-contact role? This is a local demo only.")) return;
        const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
        if (!current) return;
        current.trustedContact = { status: "accepted", consentGranted: true, acceptedAt: new Date().toISOString() };
        writeChange(current, "Demo contact consent recorded. No safety notifications are active.");
      }));
      safetyActions.append(button("Revoke nomination", "revoke-button", function () { updateTrustedContact(request, "revoked", "Trusted-contact nomination revoked."); }));
    } else if (roleState === "accepted") {
      safetyActions.append(button("Revoke trusted-contact role", "revoke-button", function () {
        if (!window.confirm(window.NafasPersonalI18n?.t("Revoke this trusted-contact designation?") || "Revoke this trusted-contact designation?")) return;
        updateTrustedContact(request, "revoked", "Trusted-contact designation revoked.");
      }));
    } else {
      safetyActions.append(button(roleState === "rejected" ? "Request trusted-contact consent again" : "Nominate as trusted safety contact", "", function () {
        const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
        if (!current || current.status !== "accepted") return;
        current.trustedContact = { status: "pending", consentGranted: false, requestedAt: new Date().toISOString() };
        writeChange(current, "Trusted-contact consent is pending. The contact must explicitly accept; no alerts are enabled.");
      }));
    }
    safetyGroup.append(safetyActions); card.append(safetyGroup);

    const removeActions = make("div", ""); removeActions.className = "family-share-actions";
    removeActions.append(button("Remove connection", "revoke-button", function () {
      if (!window.confirm(window.NafasPersonalI18n?.t("Remove this connection and turn off its sharing and trusted-contact permissions?") || "Remove this connection and turn off its sharing and trusted-contact permissions?")) return;
      const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
      if (!current) return;
      current.status = "revoked";
      current.permissions = { mood: false, activities: false, sessionStatus: false };
      current.trustedContact = { status: "revoked", consentGranted: false, revokedAt: new Date().toISOString() };
      writeChange(current, "Connection removed. Sharing and trusted-contact consent are off.");
    }));
    card.append(removeActions);
    return card;
  }
  function updateTrustedContact(request, status, message) {
    const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
    if (!current) return;
    current.trustedContact = { status: status, consentGranted: false, revokedAt: new Date().toISOString() };
    writeChange(current, message);
  }
  function pendingOwnCard(request) {
    const card = make("article", ""); card.className = "family-share-card";
    const heading = make("div", ""); heading.className = "support-contact-heading";
    heading.append(personHeading(request));
    const status = make("span", "Pending"); status.className = "support-network-status";
    heading.append(status); card.append(heading);
    const meta = make("p", (request.contactEmail || "") + " · " + (({ family: "Family member", friend: "Friend", trusted: "Other trusted person" })[request.contactType] || "Trusted person"));
    meta.className = "support-contact-meta"; meta.dataset.i18nIgnore = ""; card.append(meta);
    card.append(make("p", "Demo invitation is stored in this browser only. It has not been sent to the contact."));
    const actions = make("div", ""); actions.className = "family-share-actions";
    actions.append(button("Demo: record contact acceptance", "primary-button", function () {
      if (!window.confirm(window.NafasPersonalI18n?.t("This only records a simulated response in this browser. Continue?") || "This only records a simulated response in this browser. Continue?")) return;
      const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
      if (!current) return;
      current.status = "accepted"; current.acceptedAt = new Date().toISOString();
      current.permissions = { mood: false, activities: false, sessionStatus: false };
      current.trustedContact = { status: "off", consentGranted: false };
      current.familyEmail = current.contactEmail;
      current.familyName = current.contactName;
      current.targetEmail = current.ownerEmail;
      current.targetName = current.ownerName;
      writeChange(current, "Demo connection accepted. All optional permissions remain off.");
    }));
    actions.append(button("Demo: record rejection", "", function () {
      if (!window.confirm(window.NafasPersonalI18n?.t("Record a simulated rejection? This does not contact the person.") || "Record a simulated rejection? This does not contact the person.")) return;
      const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
      if (!current) return;
      current.status = "rejected"; current.permissions = { mood: false, activities: false, sessionStatus: false };
      current.trustedContact = { status: "revoked", consentGranted: false };
      writeChange(current, "Invitation marked rejected in this browser.");
    }));
    actions.append(button("Cancel invitation", "revoke-button", function () {
      if (!window.confirm(window.NafasPersonalI18n?.t("Cancel this pending invitation?") || "Cancel this pending invitation?")) return;
      const all = sharing.readRequests(), current = all.find(function (item) { return item.id === request.id; });
      if (!current) return;
      current.status = "cancelled"; current.permissions = { mood: false, activities: false, sessionStatus: false };
      current.trustedContact = { status: "revoked", consentGranted: false };
      writeChange(current, "Invitation cancelled. No information was shared.");
    }));
    card.append(actions);
    return card;
  }
  function pastCard(request) {
    const card = make("article", ""); card.className = "family-share-card";
    const heading = make("div", ""); heading.className = "support-contact-heading";
    heading.append(personHeading(request));
    const status = make("span", statusLabel(request.status)); status.className = "support-network-status"; heading.append(status);
    card.append(heading);
    return card;
  }
  function render() {
    manager.replaceChildren();
    if (!user) { manager.textContent = "Sign in as a Personal User to manage your support network."; return; }
    const requests = sharing.readRequests();
    const familyRequests = requests.filter(function (item) { return item.targetEmail === user.email && item.origin !== "personal"; });
    const personalRequests = requests.filter(function (item) { return item.origin === "personal" && item.ownerEmail === user.email; });
    const incoming = familyRequests.filter(function (item) { return item.status === "pending"; });
    const accepted = familyRequests.concat(personalRequests).filter(function (item) { return item.status === "accepted"; });
    const pendingOwn = personalRequests.filter(function (item) { return item.status === "pending"; });
    const history = familyRequests.concat(personalRequests).filter(function (item) { return ["rejected", "revoked", "cancelled"].includes(item.status); });

    renderSection("Incoming connection requests", incoming, "No pending connection requests. You can use the platform without connecting anyone.");
    incoming.forEach(function (request) { manager.append(requestFromFamilyCard(request)); });
    renderSection("Connected people", accepted, "No active connections. Connecting someone is optional, and sharing stays off by default.");
    accepted.forEach(function (request) { manager.append(acceptedCard(request)); });
    renderSection("Pending invitations", pendingOwn, "No invitations are waiting for a response.");
    pendingOwn.forEach(function (request) { manager.append(pendingOwnCard(request)); });
    if (history.length) {
      renderSection("Previous connection requests", history, "");
      history.forEach(function (request) { manager.append(pastCard(request)); });
    }
  }

  inviteForm?.addEventListener("submit", function (event) {
    event.preventDefault();
    if (!user) { if (inviteFeedback) inviteFeedback.textContent = "Sign in as a Personal User to invite a trusted person."; return; }
    if (!inviteForm.reportValidity()) return;
    const name = document.getElementById("support-invite-name").value.trim();
    const email = document.getElementById("support-invite-email").value.trim().toLowerCase();
    const contactType = document.getElementById("support-invite-type").value;
    if (email === String(user.email || "").toLowerCase()) { inviteFeedback.textContent = "You cannot invite your own account."; return; }
    const all = sharing.readRequests();
    const alreadyConnected = all.some(function (item) {
      return item.status === "accepted" && ((item.origin === "personal" && item.ownerEmail === user.email && item.contactEmail === email) || (item.origin !== "personal" && item.targetEmail === user.email && item.familyEmail === email));
    });
    const duplicate = all.some(function (item) {
      return ["pending", "accepted"].includes(item.status) && (
        (item.origin === "personal" && item.ownerEmail === user.email && item.contactEmail === email) ||
        (item.origin !== "personal" && item.targetEmail === user.email && item.familyEmail === email)
      );
    });
    if (alreadyConnected || duplicate) { inviteFeedback.textContent = "A pending invitation or connection already exists for this email."; return; }
    const displayName = user.displayName || user.name || "Personal User";
    all.push({
      id: "personal-" + Date.now().toString(36) + Math.random().toString(36).slice(2, 8),
      origin: "personal", ownerEmail: user.email, contactEmail: email, contactName: name, contactType: contactType,
      familyEmail: user.email, familyName: displayName, targetEmail: email, targetName: name, ownerName: displayName,
      status: "pending", createdAt: new Date().toISOString(),
      permissions: { mood: false, activities: false, sessionStatus: false },
      trustedContact: { status: "off", consentGranted: false }
    });
    if (!sharing.writeRequests(all)) { inviteFeedback.textContent = "Browser storage is unavailable; the invitation was not recorded."; return; }
    inviteForm.reset();
    inviteFeedback.textContent = "Demo invitation recorded in this browser only. No message was sent; sharing and safety consent are off.";
    render();
  });

  window.addEventListener("storage", function (event) {
    if (event.key === sharing.requestKey || event.key === sharing.summaryKey) render();
  });
  render();
});
