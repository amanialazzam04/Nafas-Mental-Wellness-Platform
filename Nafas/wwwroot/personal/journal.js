"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const key = "nafas.privateJournalEntries.v1";
  const state = window.NafasPersonalState;
  const form = document.getElementById("journal-entry-form");
  const dateInput = document.getElementById("journal-date");
  const titleInput = document.getElementById("journal-title");
  const contentInput = document.getElementById("journal-content");
  const count = document.getElementById("journal-count");
  const feedback = document.getElementById("journal-feedback");
  const list = document.getElementById("journal-entry-list");
  const entryCount = document.getElementById("journal-entry-count");
  const dialog = document.getElementById("reflection-dialog");
  const reflectionResponse = document.getElementById("reflection-response");
  let active;
  try { active = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (_) {}
  if (!active || active.role !== "user" || !active.email) {
    form.hidden = true;
    feedback.textContent = "Sign in with a Personal User demo account to use the journal.";
    return;
  }
  const today = state?.localDay() || new Date().toISOString().slice(0, 10);
  dateInput.value = today;
  dateInput.max = today;
  let editingId = null;
  let reflectionOpener = null;
  const reflectionExamples = [
    "You made space to notice what was on your mind. What feels most important to carry forward from this moment?",
    "Putting a thought into words can help you pause with it. Is there one small thing you would like to offer yourself today?",
    "Your entry reflects your own perspective. You might take a moment to notice what support or rest would feel useful."
  ];

  function read() {
    try {
      const data = JSON.parse(localStorage.getItem(key) || "{}");
      return data && Array.isArray(data[active.email]) ? data[active.email] : [];
    } catch (_) { return []; }
  }
  function write(entries) {
    try {
      const raw = JSON.parse(localStorage.getItem(key) || "{}");
      const data = raw && typeof raw === "object" && !Array.isArray(raw) ? raw : {};
      data[active.email] = entries;
      localStorage.setItem(key, JSON.stringify(data));
      return true;
    } catch (_) { return false; }
  }
  function makeAction(label, action) {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "journal-action";
    button.textContent = label;
    button.addEventListener("click", action);
    return button;
  }
  function openEditor(entry) {
    editingId = entry.id;
    dateInput.value = entry.date;
    titleInput.value = entry.title || "";
    contentInput.value = entry.content || "";
    count.textContent = String(contentInput.value.length);
    form.querySelector('[type="submit"]').textContent = "Save changes";
    feedback.textContent = "Saved entry opened for editing. Save to keep your changes.";
    titleInput.focus();
    form.scrollIntoView({ behavior: "smooth", block: "start" });
  }
  function openReflection(button) {
    reflectionOpener = button;
    const index = Math.abs(Date.now()) % reflectionExamples.length;
    reflectionResponse.textContent = reflectionExamples[index];
    dialog.showModal();
    document.getElementById("close-reflection").focus();
  }
  function render() {
    const entries = read().slice().sort((a, b) => (b.date + b.createdAt).localeCompare(a.date + a.createdAt));
    list.replaceChildren();
    entryCount.textContent = entries.length ? `${entries.length} ${entries.length === 1 ? "entry" : "entries"} stored in this browser.` : "No entries saved yet.";
    if (!entries.length) {
      const empty = document.createElement("div");
      empty.className = "journal-empty";
      empty.textContent = "Your saved entries will appear here.";
      list.append(empty);
      return;
    }
    entries.forEach(entry => {
      const card = document.createElement("article");
      card.className = "journal-entry-card";
      const date = document.createElement("p");
      date.className = "journal-entry-date";
      date.dateTime = entry.date;
      date.textContent = new Date(entry.date + "T12:00:00").toLocaleDateString(window.NafasPersonalI18n?.getLanguage() === "ar" ? "ar-JO" : "en-US", { year: "numeric", month: "long", day: "numeric" });
      const title = document.createElement("h3");
      title.textContent = entry.title || "Journal entry";
      if (entry.title) title.dataset.i18nIgnore = "";
      const body = document.createElement("p");
      body.className = "journal-entry-copy";
      body.textContent = entry.content;
      const actions = document.createElement("div");
      actions.className = "journal-entry-actions";
      actions.append(makeAction("Open / Edit", () => openEditor(entry)));
      actions.append(makeAction("AI Reflection · Mock", event => openReflection(event.currentTarget)));
      const remove = makeAction("Delete entry", function () {
        if (!window.confirm(window.NafasPersonalI18n?.t("Delete this journal entry from this browser?") || "Delete this journal entry from this browser?")) return;
        if (!write(read().filter(item => item.id !== entry.id))) {
          feedback.textContent = "Browser storage is unavailable; the entry was not deleted."; return;
        }
        feedback.textContent = "Entry deleted from this browser.";
        if (editingId === entry.id) resetEditor();
        render();
      });
      remove.classList.add("journal-delete");
      actions.append(remove);
      card.append(date, title, body, actions);
      list.append(card);
    });
  }
  function resetEditor() {
    editingId = null;
    form.reset();
    dateInput.value = today;
    count.textContent = "0";
    form.querySelector('[type="submit"]').textContent = "Save entry on this device";
  }
  contentInput.addEventListener("input", () => { count.textContent = String(contentInput.value.length); });
  form.addEventListener("submit", function (event) {
    event.preventDefault();
    if (!form.reportValidity()) return;
    const content = contentInput.value.trim();
    if (!content) { feedback.textContent = "Write a few words before saving your entry."; contentInput.focus(); return; }
    const existing = editingId ? read().find(item => item.id === editingId) : null;
    const entry = existing
      ? { ...existing, date: dateInput.value, title: titleInput.value.trim(), content, editedAt: new Date().toISOString() }
      : { id: Date.now().toString(36) + Math.random().toString(36).slice(2, 8), date: dateInput.value, title: titleInput.value.trim(), content, createdAt: new Date().toISOString() };
    const entries = existing ? state.upsertById(read(), entry) : [...read(), entry];
    if (!write(entries)) { feedback.textContent = "Browser storage is unavailable; your entry was not saved."; return; }
    resetEditor();
    feedback.textContent = existing ? "Entry updated in this browser. It was not shared." : "Entry saved in this browser. It was not sent to a server or added to Family sharing.";
    render();
  });
  document.getElementById("close-reflection").addEventListener("click", () => dialog.close());
  dialog.addEventListener("close", () => reflectionOpener?.focus());
  window.addEventListener("storage", event => { if (event.key === key) render(); });
  window.addEventListener("nafas:languagechange", render);
  render();
});
