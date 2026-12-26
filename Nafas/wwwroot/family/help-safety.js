"use strict";
document.documentElement.dataset.familyPage = "help-safety";
document.addEventListener("DOMContentLoaded", function () {
  const state = window.NafasFamilyState, active = state?.activeAccount();
  const list = document.getElementById("family-safety-notifications"), empty = document.getElementById("family-safety-empty");
  if (!state || !active || active.role !== "family" || !list) return;
  const connections = state.readShared("connections", []), notifications = state.readShared("familySafetyNotifications", []);
  const safe = state.authorizedSafetyNotifications(connections, notifications, active.email);
  list.replaceChildren();
  safe.sort((a,b) => Date.parse(b.createdAt || 0) - Date.parse(a.createdAt || 0)).forEach(item => {
    const card = document.createElement("article"); card.className = "education-card";
    const heading = document.createElement("h3"); heading.textContent = "Authorized demo safety update";
    const body = document.createElement("p"); body.textContent = typeof item.message === "string" ? item.message.slice(0, 240) : "A safety update was recorded. Contact the person directly or local emergency resources if there is immediate danger.";
    const date = document.createElement("small"); date.textContent = Number.isFinite(Date.parse(item.createdAt || "")) ? new Date(item.createdAt).toLocaleString() : "Date unavailable";
    card.append(heading, body, date); list.append(card);
  });
  if (empty) empty.hidden = safe.length > 0;
});
