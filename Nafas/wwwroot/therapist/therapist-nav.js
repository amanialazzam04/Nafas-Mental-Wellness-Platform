"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const sidebar = document.getElementById("therapist-sidebar");
  const menu = document.getElementById("therapist-menu-button");
  const overlay = document.getElementById("therapist-sidebar-overlay");
  if (!sidebar || !menu || !overlay) return;

  const nav = sidebar.querySelector(".sidebar-nav");
  const mvcMode = location.pathname.toLowerCase().startsWith("/therapist/");
  const route = (staticPath, mvcPath) => mvcMode ? mvcPath : staticPath;
  const links = () => [...nav.querySelectorAll(".nav-link")];
  const hasLink = (staticPath, mvcPath) => links().some(link => {
    const href = link.getAttribute("href");
    return href === staticPath || href === mvcPath;
  });
  const clinicalNotesPath = route("clinical-notes.html", "/Therapist/ClinicalNotes");
  const insertBeforeClinicalNotes = link => {
    const anchor = links().find(item => item.getAttribute("href") === clinicalNotesPath);
    anchor ? nav.insertBefore(link, anchor) : nav.appendChild(link);
  };

  const groupPath = route("group-sessions.html", "/Therapist/GroupSessions");
  if (!hasLink("group-sessions.html", "/Therapist/GroupSessions")) {
    const groupLink = document.createElement("a");
    groupLink.href = groupPath;
    groupLink.className = "nav-link";
    groupLink.innerHTML = '<span class="nav-icon" aria-hidden="true">◉</span><span>Group Sessions</span>';
    insertBeforeClinicalNotes(groupLink);
  }

  [
    ["therapist-chat.html", "/Therapist/TherapistChat", "Private Therapist Chat", "✉"],
    ["therapist-earnings.html", "/Therapist/Earnings", "Earnings & Promotion", "¤"]
  ].forEach(([staticPath, mvcPath, label, icon]) => {
    if (hasLink(staticPath, mvcPath)) return;
    const link = document.createElement("a");
    link.href = route(staticPath, mvcPath);
    link.className = "nav-link";
    const glyph = document.createElement("span");
    glyph.className = "nav-icon";
    glyph.setAttribute("aria-hidden", "true");
    glyph.textContent = icon;
    const text = document.createElement("span");
    text.textContent = window.TherapistI18n?.t(label) || label;
    link.append(glyph, text);
    insertBeforeClinicalNotes(link);
  });

  const currentPath = location.pathname.toLowerCase().replace(/\/+$/, "");
  links().forEach(link => {
    const targetPath = new URL(link.getAttribute("href"), location.href).pathname.toLowerCase().replace(/\/+$/, "");
    const active = targetPath === currentPath;
    link.classList.toggle("active", active);
    if (active) link.setAttribute("aria-current", "page");
    else link.removeAttribute("aria-current");
  });

  function close(returnFocus) {
    sidebar.classList.remove("open");
    overlay.classList.remove("visible");
    menu.setAttribute("aria-expanded", "false");
    if (returnFocus) menu.focus();
  }
  menu.addEventListener("click", () => {
    const open = sidebar.classList.toggle("open");
    overlay.classList.toggle("visible", open);
    menu.setAttribute("aria-expanded", String(open));
    if (open) sidebar.querySelector(".nav-link")?.focus();
  });
  overlay.addEventListener("click", () => close(true));
  document.addEventListener("keydown", event => {
    if (event.key === "Escape" && sidebar.classList.contains("open")) close(true);
  });
  window.addEventListener("resize", () => {
    if (innerWidth > 820) close(false);
  });
});