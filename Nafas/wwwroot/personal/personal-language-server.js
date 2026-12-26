"use strict";
(() => {
  const valid = value => value === "ar" || value === "en";
  const key = id => id && /^\d+$/.test(id) ? "nafas.personalLanguage.pending.v1:" + id : null;
  const pending = {
    read(id) {
      try { const value = key(id) && sessionStorage.getItem(key(id)); return valid(value) ? value : null; } catch (_) { return null; }
    },
    write(id, value) {
      try { if (key(id)) { if (valid(value)) sessionStorage.setItem(key(id), value); else sessionStorage.removeItem(key(id)); } } catch (_) {}
    }
  };
  window.NafasPersonalLanguagePending = pending;
  document.addEventListener("DOMContentLoaded", () => {
    const form = document.getElementById("personal-server-token");
    const token = form?.querySelector("input")?.value, id = form?.dataset.userId;
    const i18n = window.NafasPersonalI18n;
    if (!token || !i18n) return;
    let saved = valid(form.dataset.language) && !pending.read(id) ? form.dataset.language : null;
    let desired = i18n.getLanguage(), running = false;
    async function save() {
      if (running) return;
      running = true;
      try {
        while (desired !== saved) {
          const next = desired;
          const response = await fetch("/Personal/SaveLanguage", {
            method: "POST", credentials: "same-origin", keepalive: true,
            body: new URLSearchParams({ language: next, __RequestVerificationToken: token })
          });
          if (!response.ok || response.redirected) throw Error("Language preference was not saved");
          saved = next;
        }
        pending.write(id, null);
      } catch (_) {
        const status = document.getElementById("settings-message");
        if (status) status.textContent = i18n.t("Could not save or load your data. Please try again.");
      } finally { running = false; }
    }
    window.addEventListener("nafas:languagechange", event => {
      if (!valid(event.detail?.language)) return;
      desired = event.detail.language;
      pending.write(id, desired);
      void save();
    });
    if (pending.read(id)) void save();
  });
})();
