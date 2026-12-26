"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const el = id => document.getElementById(id);
  const form = el("journal-entry-form");
  if (!form) return;
  const date = el("journal-date"), title = el("journal-title"), content = el("journal-content");
  const list = el("journal-entry-list"), save = el("save-journal"), dialog = el("journal-confirm");
  const tr = key => window.NafasPersonalI18n?.t(key) || key;
  const token = document.querySelector("#personal-server-token input")?.value;
  const aiEnabled = el("personal-server-token")?.dataset.journalAi === "true";
  const messages = new Map();
  let editing = null, baseline, saving = false, loadVersion = 0;
  const parts = Object.fromEntries(new Intl.DateTimeFormat("en-CA", {
    timeZone:"Asia/Amman",year:"numeric",month:"2-digit",day:"2-digit"
  }).formatToParts(new Date()).map(p => [p.type,p.value]));
  const today = parts.year + "-" + parts.month + "-" + parts.day;
  date.value = today; date.max = today;
  const values = () => JSON.stringify([date.value,title.value,content.value]);
  baseline = values();
  const dirty = () => values() !== baseline;
  function count() { el("journal-count").textContent = String(content.value.length); }
  function message(id,key,state = "") {
    const node = el(id);
    if (!node) return;
    if (key) messages.set(id,key); else messages.delete(id);
    node.textContent = key ? tr(key) : "";
    node.dataset.state = state;
  }
  function label(node,key) {
    node.dataset.journalLabel = key; node.textContent = tr(key); return node;
  }
  function day(value) {
    const parsed = new Date(value + "T12:00:00Z");
    return Number.isNaN(parsed.getTime()) ? value : new Intl.DateTimeFormat(
      window.NafasPersonalI18n?.getLanguage() === "ar" ? "ar-JO" : "en-GB",
      {dateStyle:"long",timeZone:"UTC"}
    ).format(parsed);
  }
  const dates = new WeakMap();
  function countLabel(amount) {
    const arabic = window.NafasPersonalI18n?.getLanguage() === "ar";
    const number = new Intl.NumberFormat(arabic ? "ar-JO" : "en-GB").format(amount);
    return arabic ? "عدد التدوينات " + number : number + (amount === 1 ? " entry" : " entries");
  }
  async function get() {
    const response = await fetch("/Personal/JournalData",{credentials:"same-origin",cache:"no-store"});
    if (!response.ok || response.redirected) throw Error();
    return response.json();
  }
  async function post(action,fields) {
    if (!token) throw Error();
    const response = await fetch("/Personal/" + action,{
      method:"POST",credentials:"same-origin",
      body:new URLSearchParams({...fields,__RequestVerificationToken:token})
    });
    if (!response.ok || response.redirected) throw Error();
  }
  function confirmAction(heading,copy,action) {
    if (dialog.open) return Promise.resolve(false);
    const previous = document.activeElement;
    el("journal-confirm-title").textContent = tr(heading);
    el("journal-confirm-copy").textContent = tr(copy);
    label(el("journal-confirm-yes"),action);
    dialog.returnValue = "";
    return new Promise(resolve => {
      const close = () => {
        const confirmed = dialog.returnValue === "yes";
        if (previous?.isConnected) previous.focus();
        resolve(confirmed);
      };
      dialog.addEventListener("close",close,{once:true});
      dialog.showModal(); el("journal-confirm-no").focus();
    });
  }
  el("journal-confirm-no").addEventListener("click", () => dialog.close("no"));
  el("journal-confirm-yes").addEventListener("click", () => dialog.close("yes"));
  el("close-reflection").addEventListener("click", () => el("reflection-dialog").close());
  function resetEditor() {
    editing = null; form.reset(); date.value = today;
    el("journal-editing").hidden = true; el("cancel-journal-edit").hidden = true;
    baseline = values(); count();
  }
  async function openEntry(entry) {
    if (saving) return;
    if (dirty() && !await confirmAction("Replace the current draft?",
      "Your unsaved edits will be replaced by the selected entry.","Replace")) return;
    editing = entry.journalEntryId;
    date.value = entry.entryDate; title.value = entry.title || ""; content.value = entry.entryText;
    el("journal-editing").hidden = false; el("cancel-journal-edit").hidden = false;
    baseline = values(); count(); message("journal-feedback","");
    form.scrollIntoView({behavior:matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth",block:"start"});
    title.focus({preventScroll:true});
  }
  el("cancel-journal-edit").addEventListener("click", async () => {
    if (dirty() && !await confirmAction("Discard this draft?","Your unsaved changes will be discarded.","Discard")) return;
    resetEditor(); message("journal-feedback",""); title.focus();
  });
  content.addEventListener("input", () => { content.setCustomValidity(""); count(); });
  document.querySelectorAll("[data-journal-prompt]").forEach(button => button.addEventListener("click", () => {
    const prompt = tr(button.dataset.journalPrompt);
    const separator = content.value && !content.value.endsWith("\n") ? "\n" : "";
    if (content.value.length + separator.length + prompt.length > 5000) {
      message("prompt-feedback","There is not enough room for this prompt within 5000 characters.","error"); return;
    }
    content.value += separator + prompt + "\n";
    content.setCustomValidity(""); count();
    message("prompt-feedback","Prompt added to your editor.");
    content.focus(); content.setSelectionRange(content.value.length,content.value.length);
  }));
  function action(key,callback) {
    const button = label(document.createElement("button"),key);
    button.type = "button"; button.className = "journal-secondary";
    button.addEventListener("click",callback); return button;
  }
  function render(entries) {
    list.replaceChildren();
    message("journal-entry-count", entries.length ? "" : "No entries saved yet.");
    if (entries.length) el("journal-entry-count").textContent = countLabel(entries.length);
    if (!entries.length) {
      const empty = document.createElement("p"); empty.className = "journal-empty";
      label(empty,"Your saved entries will appear here."); list.append(empty); return;
    }
    entries.forEach(entry => {
      const card = document.createElement("article"); card.className = "journal-entry-card";
      const dateLine = document.createElement("p"); dateLine.className = "journal-entry-date";
      dates.set(dateLine,entry.entryDate); dateLine.textContent = day(entry.entryDate);
      const heading = document.createElement("h3"); heading.dir = "auto";
      if (entry.title) { heading.dataset.i18nIgnore = ""; heading.textContent = entry.title; }
      else label(heading,"Journal entry");
      const preview = document.createElement("p"); preview.className = "journal-entry-preview";
      preview.dir = "auto"; preview.dataset.i18nIgnore = "";
      const chars = Array.from(entry.entryText);
      preview.textContent = chars.slice(0,160).join("") + (chars.length > 160 ? "…" : "");
      const details = document.createElement("details");
      const summary = label(document.createElement("summary"),"View full entry");
      const body = document.createElement("p"); body.className = "journal-entry-copy";
      body.dir = "auto"; body.dataset.i18nIgnore = ""; body.textContent = entry.entryText;
      details.append(summary,body);
      const actions = document.createElement("div"); actions.className = "journal-entry-actions";
      actions.append(action("Open / Edit",() => void openEntry(entry)));
      const remove = action("Delete entry",async () => {
        if (!await confirmAction("Delete this journal entry?",
          "This removes the saved entry from your account. This action cannot be undone.","Delete")) return;
        remove.disabled = true;
        try {
          await post("DeleteJournal",{entryId:String(entry.journalEntryId)});
          if (editing === entry.journalEntryId) {
            editing = null; el("journal-editing").hidden = true; el("cancel-journal-edit").hidden = true;
            baseline = JSON.stringify([today,"",""]);
            message("archive-feedback","Entry deleted. Current draft remains in the editor.");
          } else message("archive-feedback","Entry deleted.");
          try { await reload(); } catch (_) { message("archive-feedback","Entry deleted. Refresh to update the archive.","error"); }
          el("archive-title").focus();
        } catch (_) { message("archive-feedback","Could not save or load your data. Please try again.","error"); }
        finally { remove.disabled = false; }
      });
      const reflection = action("AI Reflection",() => {
        if (aiEnabled) window.dispatchEvent(new CustomEvent("nafas:journal-reflection",{detail:{entryId:entry.journalEntryId}}));
        else {
          el("reflection-response").hidden = true;
          el("reflection-dialog").showModal();
          if (window.NafasSafety) window.dispatchEvent(new CustomEvent("nafas:journal-reflection",{detail:{entryId:entry.journalEntryId}}));
        }
      });
      actions.append(remove,reflection);
      card.append(dateLine,heading,preview,details,actions); list.append(card);
    });
  }
  let lastEntries = null;
  async function reload() {
    const version = ++loadVersion;
    const entries = await get();
    if (version !== loadVersion) return;
    lastEntries = entries; render(entries);
  }
  form.addEventListener("submit",async event => {
    event.preventDefault();
    if (saving) return;
    if (!content.value.trim()) {
      content.setCustomValidity(tr("Enter a journal entry before saving.")); content.reportValidity();
      message("journal-feedback","Enter a journal entry before saving.","error"); return;
    }
    if (!date.value || date.value > today) {
      message("journal-feedback","Choose today or an earlier date.","error"); return;
    }
    if (!form.reportValidity()) return;
    const fields = {date:date.value,title:title.value,content:content.value};
    if (editing !== null) fields.entryId = String(editing);
    saving = true; save.disabled = true;
    date.disabled = title.disabled = content.disabled = true;
    try {
      await post("SaveJournal",fields);
      resetEditor(); message("journal-feedback","Entry saved.");
      try { await reload(); }
      catch (_) { message("journal-feedback","Entry saved. Refresh to update the archive.","error"); }
    } catch (_) { message("journal-feedback","Could not save or load your data. Please try again.","error"); }
    finally { saving = false; save.disabled = false; date.disabled = title.disabled = content.disabled = false; }
  });
  window.addEventListener("nafas:languagechange",() => {
    document.querySelectorAll("[data-journal-label]").forEach(node => { node.textContent = tr(node.dataset.journalLabel); });
    messages.forEach((key,id) => { const node = el(id); if (node) node.textContent = tr(key); });
    document.querySelectorAll(".journal-entry-date").forEach(node => { if (dates.has(node)) node.textContent = day(dates.get(node)); });
    if (lastEntries?.length) el("journal-entry-count").textContent = countLabel(lastEntries.length);
  });
  count();
  void reload().catch(() => message("archive-feedback","Could not save or load your data. Please try again.","error"));
});
