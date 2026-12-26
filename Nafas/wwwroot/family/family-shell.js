"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const layout = document.querySelector(".family-layout.family-shell");
  if (!layout) return;
  const menu = document.getElementById("family-menu-button");
  const sidebar = document.getElementById("family-sidebar");
  const desktop = matchMedia("(min-width:1025px)");
  function sync() {
    if (!desktop.matches) layout.classList.remove("fs-collapsed");
    sidebar.inert = !desktop.matches && !sidebar.classList.contains("open");
    menu.setAttribute("aria-expanded", String(desktop.matches ? !layout.classList.contains("fs-collapsed") : sidebar.classList.contains("open")));
  }
  if (desktop.matches) {
    try { layout.classList.toggle("fs-collapsed", localStorage.getItem("nafas.familyNavCollapsed") === "true"); } catch (_) {}
  }
  menu.addEventListener("click", () => {
    if (desktop.matches) {
      const collapsed = layout.classList.toggle("fs-collapsed");
      sidebar.classList.remove("open"); document.getElementById("family-sidebar-overlay").classList.remove("visible");
      try { localStorage.setItem("nafas.familyNavCollapsed", String(collapsed)); } catch (_) {}
    }
    sync();
  });
  document.getElementById("family-sidebar-overlay").addEventListener("click", () => requestAnimationFrame(sync));
  document.addEventListener("keydown", e => { if (e.key === "Escape") requestAnimationFrame(sync); });
  desktop.addEventListener("change", sync);
  document.querySelectorAll("[data-family-language]").forEach(button => button.addEventListener("click", () => {
    const language = button.dataset.familyLanguage;
    if (window.NafasFamilyI18n?.getLanguage() === language) return;
    window.NafasFamilyI18n?.setLanguage(language);
    if (document.querySelector("#profile-form, #family-onboarding-server-form")) return;
    const token = document.querySelector("#family-shell-language-form input")?.value;
    if (token) fetch("/Family/UpdatePreferredLanguage", {method:"POST",credentials:"same-origin",
      body:new URLSearchParams({__RequestVerificationToken:token,preferredLanguage:language})}).catch(() => {});
  }));
  sync();
});
