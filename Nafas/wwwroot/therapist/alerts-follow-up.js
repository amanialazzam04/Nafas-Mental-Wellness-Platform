"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const D = window.TherapistDemo, S = window.NafasTherapistState, taskList = document.getElementById("task-list"), caseList = document.getElementById("safety-case-list");
  if (!D || !S || !taskList || !caseList) return;
  let active = "all";
  function renderTasks() {
    const items = D.tasks.filter(task => active === "all" || task.status === active); taskList.replaceChildren();
    if (!items.length) { taskList.append(D.element("div", "empty-state compact-empty", "No sample tasks match this filter.")); return; }
    items.forEach(task => { const card = D.element("article", "th-task-card"), top = D.element("div", "th-card-topline"), copy = D.element("div"); copy.append(D.element("h2", "", task.title), D.element("p", "", D.clientName(task.clientId) + " - due " + D.prettyDate(task.due))); top.append(copy, D.setStatus(task.status)); card.append(top, D.element("p", "th-task-priority", task.priority + " priority - fictional task")); if (task.status !== "completed") { const actions = D.element("div", "th-card-actions"); if (task.status === "open") { const review = D.element("button", "secondary-button", "Mark reviewed"); review.type = "button"; review.dataset.reviewTask = task.id; actions.append(review); } const done = D.element("button", "primary-button", "Mark completed"); done.type = "button"; done.dataset.completeTask = task.id; actions.append(done); card.append(actions); } taskList.append(card); });
  }
  function updateCase(id, action, detail = "") {
    const email = D.activeTherapistEmail, rows = S.readShared("alerts", []), prior = Array.isArray(rows) ? rows : [], item = prior.find(row => row?.id === id && S.canAccessAlert(row, email));
    if (!item) return false;
    const changed = S.transitionAlert(item, action, detail, new Date().toISOString()); if (!changed) return false;
    const updated = prior.map(row => row.id === id && S.canAccessAlert(row, email) ? changed : row);
    if (!S.writeShared("alerts", updated)) return false;
    D.safetyCases.splice(0, D.safetyCases.length, ...updated.filter(row => S.canAccessAlert(row, email)));
    if (action === "escalate") {
      const notices = S.readShared("notifications", []), all = Array.isArray(notices) ? notices : [];
      S.writeShared("notifications", [...all, { id: `safety-escalation-${Date.now().toString(36)}`, type: "therapist-safety-escalation", alertId: id, therapistEmail: email, createdAt: new Date().toISOString(), demo: true }].slice(-300));
    }
    return true;
  }
  function renderCases() {
    const rows = S.readShared("alerts", []), own = (Array.isArray(rows) ? rows : []).filter(item => S.canAccessAlert(item, D.activeTherapistEmail));
    D.safetyCases.splice(0, D.safetyCases.length, ...own); caseList.replaceChildren();
    if (!own.length) { caseList.append(D.element("div", "empty-state compact-empty", "No follow-ups have been assigned to this therapist.")); return; }
    own.slice().sort((a, b) => Date.parse(b.updatedAt || b.createdAt || 0) - Date.parse(a.updatedAt || a.createdAt || 0)).forEach(item => {
      const card = D.element("article", "th-task-card"), top = D.element("div", "th-card-topline"), copy = D.element("div");
      copy.append(D.element("h2", "", `${item.clientName || item.personalEmail} · authorized follow-up`), D.element("p", "", `Case: ${item.caseStatus || "open"} · Therapist follow-up: ${item.status}`)); top.append(copy, D.setStatus(item.status));
      card.append(top, D.element("p", "th-card-copy", item.summary || "No summary provided."));
      const events = D.element("div", "th-case-history"); (Array.isArray(item.events) ? item.events : []).forEach(entry => events.append(D.element("p", "", `${entry.action}${entry.detail ? ` · ${entry.detail}` : ""} · ${new Date(entry.at).toLocaleString(window.TherapistI18n?.lang() === "ar" ? "ar-JO" : "en")}`))); if (events.childElementCount) card.append(events);
      const actions = D.element("div", "th-card-actions");
      if (item.status === "assigned") { const review = D.element("button", "primary-button", "Mark reviewed / in progress"); review.type = "button"; review.addEventListener("click", () => { if (updateCase(item.id, "review")) renderCases(); }); actions.append(review); }
      if (["assigned", "in-progress"].includes(item.status)) { const escalate = D.element("button", "secondary-button", "Request safety team review · demo"); escalate.type = "button"; escalate.addEventListener("click", () => { if (updateCase(item.id, "escalate")) renderCases(); }); actions.append(escalate); }
      if (item.personalEmail && S.canMessage(D.activeTherapistEmail, item.personalEmail, S.readShared("assignments", []), S.readShared("bookings", []))) { const contact = D.element("a", "secondary-button", "Open authorized demo chat"); contact.href = "/Therapist/TherapistChat?client=" + encodeURIComponent(item.personalEmail); actions.append(contact); }
      if (["in-progress", "escalated"].includes(item.status)) {
        const form = document.createElement("form"), textarea = document.createElement("textarea"), follow = D.element("button", "secondary-button", "Record follow-up"), close = D.element("button", "primary-button", "Close therapist follow-up"); form.className = "th-followup-form"; textarea.maxLength = 1000; textarea.required = true; textarea.setAttribute("aria-label", "Document the follow-up outcome"); textarea.placeholder = "Document a minimal follow-up outcome (demo)"; follow.type = close.type = "submit"; follow.dataset.followAction = "follow-up"; close.dataset.followAction = "close"; form.append(textarea, follow, close); form.addEventListener("submit", event => { event.preventDefault(); const action = event.submitter?.dataset.followAction; if (!action || !updateCase(item.id, action, textarea.value)) { textarea.setCustomValidity("Add a follow-up outcome before saving."); textarea.reportValidity(); textarea.setCustomValidity(""); return; } renderCases(); }); card.append(form);
      }
      if (actions.childElementCount) card.append(actions);
      card.append(D.element("p", "field-hint", "Therapist follow-up status is separate from Admin case handling and does not determine risk or resolution.")); caseList.append(card);
    });
  }
  document.querySelectorAll("[data-task-filter]").forEach(button => button.addEventListener("click", () => { active = button.dataset.taskFilter; document.querySelectorAll("[data-task-filter]").forEach(item => { const selected = item === button; item.classList.toggle("active", selected); item.setAttribute("aria-pressed", String(selected)); }); renderTasks(); }));
  taskList.addEventListener("click", event => { const review = event.target.closest("[data-review-task]"), done = event.target.closest("[data-complete-task]"), id = review?.dataset.reviewTask || done?.dataset.completeTask; if (!id) return; const task = D.tasks.find(item => item.id === id); if (task) { task.status = done ? "completed" : "reviewed"; D.persist(); renderTasks(); } });
  window.addEventListener("storage", event => { if (event.key === S.sharedKeys.alerts) renderCases(); });
  window.addEventListener("nafas:therapist-languagechange", () => { renderTasks(); renderCases(); });
  renderTasks(); renderCases();
});
