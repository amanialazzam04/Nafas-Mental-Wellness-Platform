"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  if (!token) return;
  const el = id => document.getElementById(id);
  const text = (id, value) => { const node = el(id); if (node) node.textContent = value; };
  const tr = value => window.NafasPersonalI18n?.t(value) || value;
  async function post(action, fields) {
    const data = new URLSearchParams({ ...fields, __RequestVerificationToken: token });
    const response = await fetch("/Personal/" + action, { method: "POST", body: data, credentials: "same-origin" });
    if (!response.ok || response.redirected) throw new Error("Request failed");
  }
  async function get(action) {
    const response = await fetch("/Personal/" + action, { credentials: "same-origin", cache: "no-store" });
    if (!response.ok || response.redirected) throw new Error("Request failed");
    return response.json();
  }
  function failure(target) {
    if (window.NafasWellnessPresentation && ["mood-feedback","daily-progress-saved","mood-summary-results"].includes(target))
      window.NafasWellnessPresentation.setMessage(target, "Could not save or load your data. Please try again.");
    else text(target, tr("Could not save or load your data. Please try again."));
  }
  let selected = "";
  let savingMood = false;
  function moodFeedback(message, state) {
    if (window.NafasWellnessPresentation) window.NafasWellnessPresentation.setMessage("mood-feedback", message);
    else text("mood-feedback", tr(message));
    if (el("mood-feedback")) el("mood-feedback").dataset.state = state;
  }
  const buttons = [...document.querySelectorAll(".mood-option")];
  function choose(button) {
    selected = button.dataset.mood;
    if (!savingMood && el("save-mood")) el("save-mood").disabled = false;
    if (el("mood-feedback")) {
      if (window.NafasWellnessPresentation) window.NafasWellnessPresentation.setMessage("mood-feedback", "");
      else text("mood-feedback", "");
      delete el("mood-feedback").dataset.state;
    }
    buttons.forEach(b => { b.classList.toggle("selected", b === button); b.setAttribute("aria-pressed", String(b === button)); });
  }
  async function refresh() {
    if (!buttons.length) return;
    const snapshot = await get("WellnessData");
    window.NafasWellnessPresentation?.latest(snapshot.moods[0]);
    const list = el("mood-history-list");
    if (list) {
      list.replaceChildren();
      snapshot.moods.slice(0, 5).forEach(item => {
        const li = document.createElement("li");
        li.textContent = tr(item.mood) + " · " + new Date(item.recordedAt + (item.recordedAt.endsWith("Z") ? "" : "Z")).toLocaleString(window.NafasPersonalI18n?.getLanguage() === "ar" ? "ar-JO" : "en-GB", { timeZone: "Asia/Amman" });
        list.append(li);
      });
      if (!snapshot.moods.length) { const li = document.createElement("li"); li.textContent = tr("No mood check-ins saved yet."); list.append(li); }
    }
    if (snapshot.moods.length) text("mood-summary", tr(snapshot.moods[0].mood));
    const count = snapshot.completedActivities.filter(name => ["water","movement","rest","connection","enjoyment"].includes(name)).length;
    text("activity-count", count + " " + tr("activities"));
    document.querySelectorAll("[data-activity-id]").forEach(box => {
      box.checked = snapshot.completedActivities.includes(box.dataset.activityId);
      box.closest(".daily-task")?.classList.toggle("completed", box.checked);
    });
    if (el("task-progress-text")) text("task-progress-text", count + " / " + document.querySelectorAll("[data-activity-id]").length);
    const fill = el("task-progress-fill"), bar = el("task-progress-bar");
    const percent = Math.round(count / 5 * 100);
    if (fill) fill.style.width = percent + "%";
    if (bar) bar.setAttribute("aria-valuenow", String(percent));
    text("dashboard-wellness-progress-text", count + " / 5");
    const dashboardFill=el("dashboard-wellness-progress-fill"), dashboardBar=el("dashboard-wellness-progress");
    if(dashboardFill) dashboardFill.style.width=percent+"%";
    if(dashboardBar) dashboardBar.setAttribute("aria-valuenow",String(percent));
  }
  buttons.forEach(button => button.addEventListener("click", async () => {
    choose(button);
    if (el("save-mood")) return;
    try { await post("SaveMood", { mood: selected }); await refresh(); text("mood-summary-text", tr("Mood check-in saved.")); }
    catch (_) { failure("mood-summary-text"); }
  }));
  el("save-mood")?.addEventListener("click", async () => {
    const saveButton = el("save-mood");
    if (saveButton.disabled || savingMood) return;
    if (!selected) { moodFeedback("Please choose a mood before saving.", "error"); return; }
    savingMood = true;
    saveButton.disabled = true;
    buttons.forEach(button => button.disabled = true);
    const note = el("mood-note");
    if (note) note.disabled = true;
    let saved = false;
    try {
      await post("SaveMood", { mood: selected[0].toUpperCase() + selected.slice(1), reflection: note?.value || "" });
      saved = true;
      if (note) note.value = "";
      moodFeedback("Mood check-in saved.", "saved");
      try { await refresh(); }
      catch (_) { moodFeedback("Mood saved. Refresh to update the display.", "saved"); }
    } catch (_) { moodFeedback("Could not save or load your data. Please try again.", "error"); }
    finally {
      savingMood = false;
      buttons.forEach(button => button.disabled = false);
      if (note) note.disabled = false;
      saveButton.disabled = saved;
    }
  });
  el("mood-note")?.addEventListener("input", () => {
    if (selected && !savingMood && el("save-mood")) el("save-mood").disabled = false;
  });
  document.querySelectorAll("[data-activity-id]").forEach(box => box.addEventListener("change", async () => {
    box.disabled = true;
    try {
      await post("SaveActivity", { name: box.dataset.activityId, completed: String(box.checked) });
      box.closest(".daily-task")?.classList.toggle("completed", box.checked);
      try { await refresh(); }
      catch (_) {
        if (window.NafasWellnessPresentation) window.NafasWellnessPresentation.setMessage("daily-progress-saved", "Progress saved. Refresh to update the display.");
        else failure("daily-progress-saved");
        return;
      }
      if (window.NafasWellnessPresentation) window.NafasWellnessPresentation.setMessage("daily-progress-saved", "Progress saved.");
      else text("daily-progress-saved", tr("Progress saved."));
    }
    catch (_) { box.checked = !box.checked; failure("daily-progress-saved"); }
    finally { box.disabled = false; }
  }));
  if (buttons.length) refresh().catch(() => failure(el("mood-feedback") ? "mood-feedback" : "mood-summary-text"));
  const form = el("journal-entry-form");
  if (form) {
    const date = el("journal-date"), title = el("journal-title"), content = el("journal-content"), list = el("journal-entry-list");
    let editing = null;
    const parts = Object.fromEntries(new Intl.DateTimeFormat("en-CA", { timeZone:"Asia/Amman", year:"numeric", month:"2-digit", day:"2-digit" }).formatToParts(new Date()).map(p => [p.type,p.value]));
    const today = parts.year + "-" + parts.month + "-" + parts.day;
    date.value = today; date.max = today;
    content.addEventListener("input", () => text("journal-count", content.value.length));
    async function render() {
      const entries = await get("JournalData");
      list.replaceChildren(); text("journal-entry-count", entries.length + " " + tr("entries"));
      if (!entries.length) { const empty = document.createElement("div"); empty.className = "journal-empty"; empty.textContent = tr("Your saved entries will appear here."); list.append(empty); }
      entries.forEach(entry => {
        const card = document.createElement("article"); card.className = "journal-entry-card";
        const heading = document.createElement("h3"); heading.textContent = entry.title || tr("Journal entry"); heading.dataset.i18nIgnore = "";
        const day = document.createElement("p"); day.textContent = entry.entryDate;
        const body = document.createElement("p"); body.className = "journal-entry-copy"; body.textContent = entry.entryText; body.dataset.i18nIgnore = "";
        const actions = document.createElement("div"); actions.className = "journal-entry-actions";
        function action(label, callback) { const b = document.createElement("button"); b.type = "button"; b.className = "journal-action"; b.textContent = tr(label); b.addEventListener("click", callback); actions.append(b); }
        action("Open / Edit", () => { editing = entry.journalEntryId; date.value = entry.entryDate; title.value = entry.title || ""; content.value = entry.entryText; text("journal-count", content.value.length); form.scrollIntoView(); title.focus(); });
        action("Delete entry", async () => { if (!confirm(tr("Delete this journal entry?"))) return; try { await post("DeleteJournal", { entryId: String(entry.journalEntryId) }); await render(); } catch (_) { failure("journal-feedback"); } });
        action("AI Reflection", () => {
          if (el("personal-server-token")?.dataset.journalAi === "true") {
            window.dispatchEvent(new CustomEvent("nafas:journal-reflection", { detail: { entryId: entry.journalEntryId } }));
            return;
          }
          const dialog = el("reflection-dialog"); text("reflection-response", tr("AI Reflection is currently unavailable."));
          el("reflection-response").hidden = false; dialog?.showModal();
        });
        card.append(day, heading, body, actions); list.append(card);
      });
    }
    el("close-reflection")?.addEventListener("click", () => el("reflection-dialog")?.close());
    form.addEventListener("submit", async event => {
      event.preventDefault(); if (!form.reportValidity()) return;
      try {
        const fields = { date: date.value, title: title.value, content: content.value };
        if (editing !== null) fields.entryId = String(editing);
        await post("SaveJournal", fields); editing = null; form.reset(); date.value = today; text("journal-count", 0); await render(); text("journal-feedback", tr("Entry saved."));
      } catch (_) { failure("journal-feedback"); }
    });
    render().catch(() => failure("journal-feedback"));
  }
  for (const [buttonId, action, listId, format] of [
    ["load-mood-history", "MoodHistory", "private-mood-history", row => row.moodValue + " · " + new Date(row.recordedAt+"Z").toLocaleString(undefined,{timeZone:"Asia/Amman"}) + (row.reflection ? " · "+row.reflection : "")],
    ["load-activity-history", "ActivityHistory", "private-activity-history", row => row.activityName + " · " + row.activityDate + " · " + (row.isCompleted ? tr("Completed") : tr("Not completed"))]
  ]) {
    let page=1;
    el(buttonId)?.addEventListener("click", async () => {
      const list=el(listId);
      try {
        const rows=await get(action+"?page="+page);
        if(page===1) list.replaceChildren();
        rows.forEach(row=>{const item=window.NafasWellnessPresentation?.historyItem(row,action) || document.createElement("li");item.dataset.i18nIgnore="";if (!window.NafasWellnessPresentation) item.textContent=format(row);list.append(item);});
        if(!rows.length && page===1){const item=document.createElement("li");item.textContent=tr("No records yet.");list.append(item);}
        page++;
        if(rows.length<50) el(buttonId).disabled=true;
      } catch (_) { failure(listId); }
    });
  }
  const summaryForm = el("mood-summary-form");
  summaryForm?.addEventListener("submit", async event => {
    event.preventDefault();
    try {
      const r=await fetch("/Personal/MoodSummary?"+new URLSearchParams(new FormData(summaryForm)),{cache:"no-store"});
      if(!r.ok || r.redirected) throw Error();
      const counts=await r.json();
      if (window.NafasWellnessPresentation) { window.NafasWellnessPresentation.chart(counts); return; }
      text("mood-summary-results", counts.length ? counts.map(c=>tr(c.mood)+": "+c.count).join(" · ") : tr("No mood check-ins saved yet."));
    } catch (_) { el("mood-summary-chart")?.replaceChildren(); failure("mood-summary-results"); }
  });
  const menu = el("menu-button"), sidebar = el("sidebar"), overlay = el("sidebar-overlay");
  function toggleMenu(open) { sidebar?.classList.toggle("open", open); overlay?.classList.toggle("visible", open); menu?.setAttribute("aria-expanded", String(open)); }
  menu?.addEventListener("click", () => toggleMenu(!sidebar?.classList.contains("open")));
  overlay?.addEventListener("click", () => toggleMenu(false));
  document.addEventListener("keydown", event => { if (event.key === "Escape") toggleMenu(false); });
  document.querySelectorAll("[data-profile-request], #start-trial-button, #subscription-action, #subscription-cancel-renewal, #request-assigned-therapist, #accept-assigned-therapist, #remove-assigned-therapist, #reset-settings").forEach(button => {
    button.disabled = true; button.title = tr("Currently unavailable.");
  });
  const photoForm = el("personal-photo-form");
  photoForm?.addEventListener("submit", async event => {
    event.preventDefault();
    try {
      const response = await fetch("/Personal/SaveProfilePhoto", {method:"POST",body:new FormData(photoForm)});
      if (!response.ok || response.redirected) throw Error();
      text("photo-feedback", tr("Photo saved.")); photoForm.reset();
    } catch (_) { failure("photo-feedback"); }
  });
  const languageSelect = el("language-select");
  el("save-settings")?.addEventListener("click", async () => {
    if (!languageSelect) return;
    const profile = el("personal-profile-form");
    const fields = Object.fromEntries(new FormData(profile));
    fields.language = languageSelect.value === "English" ? "en" : "ar";
    try {
      await post("SaveLanguage", { language: fields.language });
      window.NafasPersonalI18n?.setLanguage(fields.language);
      text("settings-message", tr("Preferences saved."));
    } catch (_) { failure("settings-message"); }
  });
  const profile = el("personal-profile-form");
  profile?.addEventListener("submit", async event => {
    event.preventDefault();
    const fields = Object.fromEntries(new FormData(profile));
    try { await post("SavePersonalProfile", fields); window.NafasPersonalI18n?.setLanguage(fields.language); text("profile-name-feedback", tr("Profile updated.")); }
    catch (_) { failure("profile-name-feedback"); }
  });
});
