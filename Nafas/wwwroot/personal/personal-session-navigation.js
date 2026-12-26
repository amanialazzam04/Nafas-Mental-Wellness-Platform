"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const ids = ["find-tab", "chats-tab", "sessions-tab", "support-tab"];
  const hub = document.getElementById("sessions-hub");
  const back = document.querySelector(".service-back");
  function open(id) {
    if (!ids.includes(id)) return;
    hub.hidden = true; back.hidden = false;
    ids.forEach(key => { document.getElementById(key).hidden = key !== id; });
    document.querySelector(".page-header")?.scrollIntoView();
  }
  document.querySelectorAll("[data-open-tab]").forEach(button => button.addEventListener("click", () => open(button.dataset.openTab)));
  document.querySelector("[data-open-hub]")?.addEventListener("click", () => {
    ids.forEach(key => { document.getElementById(key).hidden = true; });
    hub.hidden = false; back.hidden = true;
  });
  if (new URLSearchParams(location.search).get("tab") === "sessions-tab") open("sessions-tab");
  document.getElementById("open-private-reflection")?.addEventListener("click", () => {
    const panel = document.getElementById("personal-reflection"); panel.hidden = false;
    document.getElementById("reflection-title")?.focus(); panel.scrollIntoView();
  });
  document.getElementById("save-venting")?.addEventListener("click", () => {
    document.getElementById("venting-entry").value = "";
    document.getElementById("reflection-count").textContent = "0";
    document.getElementById("reflection-message").textContent = window.NafasPersonalI18n?.t("Reflection closed without saving.") || "Reflection closed without saving.";
  });
  document.getElementById("venting-entry")?.addEventListener("input", event => {
    document.getElementById("reflection-count").textContent = String(event.target.value.length);
  });
  document.getElementById("therapist-chat-form")?.querySelectorAll("button,textarea").forEach(node => { node.disabled = true; });
});
