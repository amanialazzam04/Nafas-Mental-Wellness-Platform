"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const sidebar = document.getElementById("admin-sidebar");
  const menu = document.getElementById("admin-menu-button");
  const overlay = document.getElementById("admin-sidebar-overlay");
  const narrow = window.matchMedia("(max-width: 900px)");
  function syncNavigation() {
    if (sidebar) sidebar.inert = narrow.matches && !sidebar.classList.contains("open");
  }
  function closeNavigation() {
    if (!narrow.matches || !sidebar || sidebar.inert) return;
    sidebar.classList.remove("open"); overlay?.classList.remove("visible");
    menu?.setAttribute("aria-expanded", "false"); syncNavigation(); menu?.focus();
  }
  menu?.addEventListener("click", () => { syncNavigation(); if (sidebar?.classList.contains("open")) sidebar.querySelector("a")?.focus(); });
  overlay?.addEventListener("click", closeNavigation);
  document.addEventListener("keydown", e => { if (e.key === "Escape") closeNavigation(); });
  narrow.addEventListener("change", () => { sidebar?.classList.remove("open"); overlay?.classList.remove("visible"); menu?.setAttribute("aria-expanded","false"); syncNavigation(); });
  syncNavigation();

  if (!window.HTMLDialogElement || !HTMLDialogElement.prototype.showModal) return;
  const dialog = document.createElement("dialog");
  dialog.className = "admin-confirm";
  dialog.setAttribute("aria-labelledby", "admin-confirm-title");
  const title = document.createElement("h2"); title.id = "admin-confirm-title";
  const message = document.createElement("p");
  const actions = document.createElement("div"); actions.className = "admin-confirm-actions";
  const cancel = document.createElement("button"); cancel.type = "button";
  const confirm = document.createElement("button"); confirm.type = "button"; confirm.value = "confirm";
  actions.append(cancel, confirm); dialog.append(title, message, actions); document.body.append(dialog);
  let pending = null, approved = false;
  const tr = text => window.NafasAdminI18n?.t(text) || text;
  document.addEventListener("submit", e => {
    const form = e.target;
    if (approved || !(form instanceof HTMLFormElement) || form.method.toLowerCase() !== "post" ||
        !form.closest(".portal-container")) return;
    e.preventDefault();
    pending = { form, submitter: e.submitter };
    title.textContent = tr("Confirm action");
    message.textContent = tr("This action will update existing records. Review your selection before continuing.");
    cancel.textContent = tr("Cancel"); confirm.textContent = tr("Confirm");
    dialog.showModal(); cancel.focus();
  });
  cancel.addEventListener("click", () => dialog.close());
  confirm.addEventListener("click", () => {
    const selected = pending; dialog.close();
    if (!selected) return;
    approved = true;
    try { selected.form.requestSubmit(selected.submitter || undefined); } finally { approved = false; }
  });
  dialog.addEventListener("close", () => { pending?.submitter?.focus(); pending = null; });
});
