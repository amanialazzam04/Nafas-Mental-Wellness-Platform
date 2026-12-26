"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const form = document.getElementById("ticket-form"), root = document.getElementById("tickets");
  const feedback = document.getElementById("feedback");
  if (!form || !root) return;
  async function get(path) {
    const response = await fetch(path, {cache:"no-store",credentials:"same-origin"});
    if (!response.ok || response.redirected) throw Error();
    return response.json();
  }
  async function post(path, element) {
    const response = await fetch(path, {method:"POST",body:new URLSearchParams(new FormData(element)),credentials:"same-origin"});
    if (!response.ok || response.redirected) throw Error();
  }
  async function load() {
    const tickets = await get("/Shared/MyTickets");
    root.replaceChildren();
    if (!tickets.length) {
      const empty = document.createElement("p"); empty.textContent = "No support requests yet."; root.append(empty);
    }
    for (const ticket of tickets) {
      const card = document.createElement("article"), title = document.createElement("strong"), status = document.createElement("span");
      card.className = "pf-ticket"; title.dataset.i18nIgnore = ""; title.textContent = ticket.subject;
      status.className = "pf-badge"; status.textContent = ticket.status;
      card.append(title,status);
      if (ticket.resolution) {
        const resolution = document.createElement("p"); resolution.dataset.i18nIgnore = ""; resolution.textContent = ticket.resolution; card.append(resolution);
      }
      root.append(card);
    }
  }
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const button = form.querySelector("button"); button.disabled = true;
    try {
      await post("/Shared/SubmitTicket", form);
      form.reset(); feedback.textContent = "Request saved";
      try { await load(); } catch (_) { root.textContent = "Unavailable"; }
    } catch (_) { feedback.textContent = "Request unavailable or already submitted"; }
    finally { button.disabled = false; }
  });
  load().catch(() => root.textContent = "Unavailable");
  const group = document.getElementById("group-report-form");
  if (!group) return;
  const button = group.querySelector("button"), groupFeedback = document.getElementById("group-report-feedback");
  button.disabled = true;
  get("/Shared/ReportableGroups").then(rows => {
    for (const item of rows) {
      const option = document.createElement("option"); option.value = item.supportGroupId;
      option.textContent = item.groupName; option.dataset.i18nIgnore = ""; group.elements.groupId.append(option);
    }
    button.disabled = !rows.length;
    if (!rows.length) groupFeedback.textContent = "No reportable groups available.";
  }).catch(() => groupFeedback.textContent = "Unavailable");
  group.addEventListener("submit", async event => {
    event.preventDefault(); button.disabled = true;
    try {
      await post("/Shared/ReportGroup", group); group.elements.reason.value = "";
      groupFeedback.textContent = "Report saved";
    } catch (_) { groupFeedback.textContent = "Request unavailable or duplicate"; }
    finally { button.disabled = false; }
  });
});
