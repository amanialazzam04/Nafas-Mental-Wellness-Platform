
document.addEventListener("DOMContentLoaded", function () {
  const state = window.NafasPersonalState;
  const profileForm = document.getElementById("personal-profile-form");
  const displayNameInput = document.getElementById("personal-display-name");
  const profileNameFeedback = document.getElementById("profile-name-feedback");
  let activeAccount = null;
  try { activeAccount = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (error) {}
  if (displayNameInput && activeAccount && activeAccount.role === "user") {
    displayNameInput.value = typeof activeAccount.displayName === "string" ? activeAccount.displayName : activeAccount.name || "";
  }
  const accountEmail = document.getElementById("personal-account-email");
  if (accountEmail) accountEmail.textContent = activeAccount?.role === "user" ? activeAccount.email : "";
  if (profileForm && displayNameInput) {
    profileForm.addEventListener("submit", function (event) {
      event.preventDefault();
      const name = displayNameInput.value.trim();
      if (!name) {
        profileNameFeedback.textContent = window.NafasPersonalI18n?.t("Enter a name to save.") || "Enter a name to save.";
        return;
      }
      try {
        const account = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null");
        if (!account || account.role !== "user") throw new Error("No active Personal demo account.");
        account.displayName = name;
        sessionStorage.setItem("nafas.activeDemoAccount.v1", JSON.stringify(account));
        const storageKey = "nafas.frontendDemoAccounts.v1";
        const accounts = JSON.parse(localStorage.getItem(storageKey) || "{}");
        if (accounts[account.email]) accounts[account.email].displayName = name;
        localStorage.setItem(storageKey, JSON.stringify(accounts));
        profileNameFeedback.textContent = "Profile name saved in this browser demo.";
      } catch (error) {
        profileNameFeedback.textContent = window.NafasPersonalI18n?.t("The profile name could not be saved in this browser session.") || "The profile name could not be saved in this browser session.";
      }
    });
  }

  const settingsMessage = document.getElementById("settings-message");

  const settingIds = [
    "private-profile",
    "share-progress",
    "personal-recommendations",
    "usage-analytics",
    "product-updates",
    "email-notifications",
    "session-reminders",
    "language-select"
  ];

  const defaultSettings = {};
  // Keep the markup defaults separate from saved preferences so Reset restores them.
  settingIds.forEach(function (id) {
    const element = document.getElementById(id);

    defaultSettings[id] =
      element.type === "checkbox"
        ? element.checked
        : element.value;
  });

  const savedSettings = state?.read("profilePreferences", {});
  if (savedSettings && typeof savedSettings === "object") {
    settingIds.forEach(function (id) {
      const element = document.getElementById(id);
      if (!Object.prototype.hasOwnProperty.call(savedSettings, id)) return;
      if (element.type === "checkbox") element.checked = Boolean(savedSettings[id]);
      else element.value = savedSettings[id];
    });
  }

  function showMessage(message) {
    settingsMessage.textContent = message;
  }

  function getCurrentSettings() {
    const settings = {};

    settingIds.forEach(function (id) {
      const element = document.getElementById(id);

      settings[id] =
        element.type === "checkbox"
          ? element.checked
          : element.value;
    });

    return settings;
  }

  // Save is a prototype action. Nothing is sent to a database.
  document.getElementById("save-settings").addEventListener("click", function () {
    const settings = getCurrentSettings();
    const saved = state?.write("profilePreferences", settings);
    const languageSelect = document.getElementById("language-select");
    if (languageSelect) window.NafasPersonalI18n?.setLanguage(languageSelect.value);
    showMessage(saved ? "Preferences saved in this browser for this demo account." : "Preferences could not be saved in this browser.");
  });

  // Restore and persist the markup defaults.
  document.getElementById("reset-settings").addEventListener("click", function () {
    settingIds.forEach(function (id) {
      const element = document.getElementById(id);

      if (element.type === "checkbox") {
        element.checked = defaultSettings[id];
      } else {
        element.value = defaultSettings[id];
      }
    });

    const saved = state?.write("profilePreferences", defaultSettings);
    const languageSelect = document.getElementById("language-select");
    if (languageSelect) window.NafasPersonalI18n?.setLanguage(languageSelect.value);

    showMessage(saved ? "Your preferences have been reset to their initial values." : "Preferences could not be reset in this browser.");
  });

  // Show and hide the data management information.
  const dataRequestButton = document.getElementById("data-request");
  const dataRequestPanel = document.getElementById("data-request-panel");

  dataRequestButton.addEventListener("click", function () {
    dataRequestPanel.hidden = !dataRequestPanel.hidden;

    dataRequestButton.textContent = dataRequestPanel.hidden
      ? "View Options"
      : "Hide Options";
  });

  document.getElementById("close-data-options").addEventListener("click", function () {
    dataRequestPanel.hidden = true;
    dataRequestButton.textContent = "View Options";
  });

  function renderProfileRequests() {
    const list = document.getElementById("profile-request-history");
    if (!list) return;
    const requests = state?.read("profileRequests", []);
    list.replaceChildren();
    (Array.isArray(requests) ? requests : []).slice().reverse().forEach(function (request) {
      const item = document.createElement("li");
      item.textContent = request.type + " request · " + request.status + " · " + new Date(request.createdAt).toLocaleDateString();
      list.append(item);
    });
  }
  document.querySelectorAll("[data-profile-request]").forEach(function (button) {
    button.addEventListener("click", function () {
      const type = button.dataset.profileRequest;
      const next = state?.update("profileRequests", [], requests => [...(Array.isArray(requests) ? requests : []), { id: Date.now().toString(36), type, status: "demo-requested", createdAt: new Date().toISOString() }].slice(-50));
      showMessage(next ? "Demo request recorded in this browser. No data was exported or deleted." : "The demo request could not be saved.");
      renderProfileRequests();
    });
  });
  renderProfileRequests();

  const assignedSelect = document.getElementById("assigned-therapist-select");
  const assignedStatus = document.getElementById("assigned-therapist-status");
  const requestAssigned = document.getElementById("request-assigned-therapist");
  const acceptAssigned = document.getElementById("accept-assigned-therapist");
  const removeAssigned = document.getElementById("remove-assigned-therapist");
  const therapistWellnessList = document.getElementById("therapist-wellness-permission-list");
  const therapistAssignmentsKey = "nafas.therapistAssignments.v1";
  const personalEmail = String(activeAccount?.email || "").trim().toLowerCase();
  function readTherapistAssignments() { try { const value = JSON.parse(localStorage.getItem(therapistAssignmentsKey) || "[]"); return Array.isArray(value) ? value : []; } catch (_) { return []; } }
  function writeTherapistAssignment(assignment, status) {
    if (!assignment?.email || !personalEmail) return false;
    const rows = readTherapistAssignments(), prior = rows.filter(item => item.personalEmail === personalEmail && item.status === "assigned");
    if (status === "pending-therapist-approval" && prior.some(item => item.therapistEmail !== assignment.email)) return false;
    const existing = rows.find(item => item.personalEmail === personalEmail && item.therapistEmail === assignment.email);
    const record = { ...(existing || {}), id: existing?.id || `ta-${Date.now().toString(36)}-${personalEmail.replace(/[^a-z0-9]/g, "")}`, personalEmail, personalName: activeAccount?.displayName || activeAccount?.name || "Personal User", therapistEmail: assignment.email, therapistName: assignment.name, status, updatedAt: new Date().toISOString() };
    const next = [...rows.filter(item => !(item.personalEmail === personalEmail && item.therapistEmail === assignment.email)), record];
    try { localStorage.setItem(therapistAssignmentsKey, JSON.stringify(next)); return true; } catch (_) { return false; }
  }
  let providers = {};
  try { providers = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) {}
  Object.entries(providers && typeof providers === "object" ? providers : {}).forEach(([email, provider]) => {
    if (provider?.role !== "therapist" || provider.therapistApplication?.status !== "approved" || provider.therapistDirectoryListing?.enabled !== true) return;
    const details = provider.therapistApplication.details || {};
    const option = document.createElement("option");
    option.value = email;
    option.textContent = details.name || provider.name || "Approved therapist";
    assignedSelect?.append(option);
  });
  function renderAssignedTherapist() {
    let assignment = state?.read("assignedTherapist", null);
    const shared = readTherapistAssignments().find(item => item.personalEmail === personalEmail && !["ended", "declined"].includes(item.status));
    if (shared) { const status = shared.status === "assigned" ? "accepted" : shared.status === "pending-therapist-approval" ? "pending" : shared.status; assignment = { email: shared.therapistEmail, name: shared.therapistName, status }; state?.write("assignedTherapist", assignment); }
    if (!assignment || !assignment.email) {
      if (assignedStatus) assignedStatus.textContent = "No therapist is assigned. Booking another therapist does not assign them.";
      if (acceptAssigned) acceptAssigned.hidden = true;
      if (removeAssigned) removeAssigned.hidden = true;
      return;
    }
    if (assignedSelect) assignedSelect.value = assignment.email;
    if (assignedStatus) assignedStatus.textContent = assignment.name + " · " + (assignment.status === "accepted" ? "Assigned after both parties accepted · demo" : assignment.status === "pending" ? "Request pending therapist review" : assignment.status === "awaiting-user-acceptance" ? "Therapist accepted · your acceptance is needed" : "Assignment ended");
    if (acceptAssigned) acceptAssigned.hidden = assignment.status !== "awaiting-user-acceptance";
    if (removeAssigned) removeAssigned.hidden = assignment.status === "removed";
    renderTherapistWellnessPermissions();
  }
  requestAssigned?.addEventListener("click", function () {
    const email = assignedSelect?.value;
    const provider = providers[email];
    if (!email || !provider || provider.therapistApplication?.status !== "approved" || provider.therapistDirectoryListing?.enabled !== true) {
      if (assignedStatus) assignedStatus.textContent = "Choose an approved, listed therapist first.";
      return;
    }
    const existing = state?.read("assignedTherapist", null);
    if (existing?.email && existing.status !== "removed" && existing.email !== email && !window.confirm("Change the assigned therapist request? This records a local demo change and does not contact either therapist.")) return;
    const name = assignedSelect.options[assignedSelect.selectedIndex].textContent;
    const next = { email, name, status: "pending", requestedAt: new Date().toISOString() };
    if (!writeTherapistAssignment(next, "pending-therapist-approval")) { if (assignedStatus) assignedStatus.textContent = "An assigned therapist already exists; end that relationship before requesting another."; return; }
    state?.write("assignedTherapist", next);
    renderAssignedTherapist();
  });
  acceptAssigned?.addEventListener("click", function () {
    const assignment = state?.read("assignedTherapist", null);
    if (!assignment || assignment.status !== "awaiting-user-acceptance") return;
    if (!window.confirm("Accept this therapist assignment? You may end it later.")) return;
    const rows = readTherapistAssignments(), shared = rows.find(item => item.personalEmail === personalEmail && item.therapistEmail === assignment.email);
    if (!shared || shared.status !== "awaiting-user-acceptance") return;
    const updated = window.NafasTherapistState?.transitionAssignment(shared, "user-accept") || { ...shared, status: "assigned", userAcceptedAt: new Date().toISOString() };
    try { localStorage.setItem(therapistAssignmentsKey, JSON.stringify(rows.map(item => item.id === shared.id ? updated : item))); } catch (_) { return; }
    state.write("assignedTherapist", { ...assignment, status: "accepted", acceptedAt: updated.userAcceptedAt });
    renderAssignedTherapist();
  });
  removeAssigned?.addEventListener("click", function () {
    const assignment = state?.read("assignedTherapist", null), rows = readTherapistAssignments();
    if (assignment?.email) { const shared = rows.find(item => item.personalEmail === personalEmail && item.therapistEmail === assignment.email); if (shared) { shared.status = "ended"; shared.endedAt = new Date().toISOString(); try { localStorage.setItem(therapistAssignmentsKey, JSON.stringify(rows)); } catch (_) {} } }
    state?.write("assignedTherapist", { status: "removed", removedAt: new Date().toISOString() });
    if (assignedSelect) assignedSelect.value = "";
    renderAssignedTherapist();
  });
  renderAssignedTherapist();
  window.addEventListener("storage", event => { if (event.key === therapistAssignmentsKey) { renderAssignedTherapist(); renderTherapistWellnessPermissions(); } });
  function renderTherapistWellnessPermissions(){if(!therapistWellnessList)return;therapistWellnessList.replaceChildren();const eligible=readTherapistAssignments().filter(item=>item.personalEmail===personalEmail&&item.status==="assigned");if(!eligible.length){const empty=document.createElement("p");empty.textContent="No assigned therapist is eligible for wellness sharing.";therapistWellnessList.append(empty);return;}eligible.forEach(item=>{const label=document.createElement("label"),check=document.createElement("input"),copy=document.createTextNode(window.NafasPersonalI18n?.t("Allow {therapist} to view my self-reported mood summaries and weekly activity progress",{therapist:item.therapistName||item.therapistEmail})||`Allow ${item.therapistName||item.therapistEmail} to view my self-reported mood summaries and weekly activity progress`);check.type="checkbox";check.checked=item.permissions?.therapistWellness===true;check.addEventListener("change",()=>{const updated=window.NafasTherapistState?.persistTherapistWellnessConsent(personalEmail,item.therapistEmail,check.checked);if(!updated){check.checked=!check.checked;return;}window.dispatchEvent(new CustomEvent("nafas:wellness-permission-change",{detail:{personalEmail,therapistEmail:item.therapistEmail,allowed:check.checked}}));});label.append(check,copy);therapistWellnessList.append(label);});}  const notificationList = document.getElementById("personal-safety-notifications");
  if (notificationList) {
    const notifications = state?.read("safetyNotifications", []);
    notificationList.replaceChildren();
    if (!Array.isArray(notifications) || !notifications.length) {
      const empty = document.createElement("li"); empty.textContent = "No safety notifications recorded."; notificationList.append(empty);
    } else notifications.filter(notification => notification && typeof notification === "object" && !Array.isArray(notification)).forEach(function (notification) {
      const item = document.createElement("li");
      const recipients = Array.isArray(notification.notifiedParties) && notification.notifiedParties.length ? notification.notifiedParties.filter(name => typeof name === "string").map(name => name.slice(0, 80)).join(", ") : "No parties recorded as notified";
      const status = ["open", "pending", "sent", "closed", "failed"].includes(notification.status) ? notification.status : "Status recorded";
      const closure = status === "closed" || notification.closedAt ? "Closure does not confirm that a person is safe." : "";
      item.textContent = [String(notification.reference || "Alert reference unavailable").slice(0, 80), status, notification.createdAt && Number.isFinite(Date.parse(notification.createdAt)) ? new Date(notification.createdAt).toLocaleDateString() : "Date unavailable", recipients, closure].filter(Boolean).join(" · ");
      notificationList.append(item);
    });
  }

  // Highlight the settings section currently being vieied.
  const sectionLinks = document.querySelectorAll(".settings-nav-link");

  sectionLinks.forEach(function (link) {
    link.addEventListener("click", function () {
      sectionLinks.forEach(function (item) {
        item.classList.remove("active");
      });

      link.classList.add("active");
    });
  });
});
