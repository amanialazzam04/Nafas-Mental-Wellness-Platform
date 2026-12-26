"use strict";
document.documentElement.dataset.adminPage = "security-audit-logs";
document.addEventListener("DOMContentLoaded", function () {
  const state = window.NafasAdminState, search = document.getElementById("audit-search"), category = document.getElementById("audit-category"), from = document.getElementById("audit-from"), to = document.getElementById("audit-to"), list = document.getElementById("audit-event-list");
  if (!state?.can("audit.view")) return;
  function render() {
    const rows = state.auditRows(), categories = [...new Set(rows.map(row => row.action))].sort(), selected = category.value;
    category.replaceChildren(new Option("All events", "all")); categories.forEach(value => category.append(new Option(value, value))); category.value = categories.includes(selected) ? selected : "all";
    const query = search.value.trim().toLowerCase(), start = from.value ? Date.parse(`${from.value}T00:00:00`) : -Infinity, end = to.value ? Date.parse(`${to.value}T23:59:59`) : Infinity;
    const filtered = rows.filter(row => (category.value === "all" || row.action === category.value) && (!query || `${row.action} ${row.targetId} ${row.adminId} ${row.reason || ""}`.toLowerCase().includes(query)) && Date.parse(row.timestamp) >= start && Date.parse(row.timestamp) <= end).sort((a, b) => b.timestamp.localeCompare(a.timestamp));
    list.replaceChildren(); if (!filtered.length) { const empty = document.createElement("div"); empty.className = "empty-state"; empty.innerHTML = "<h3>No audit events match</h3><p>Recorded Admin actions will appear here.</p>"; list.append(empty); return; }
    filtered.forEach(item => { const card = document.createElement("article"), title = document.createElement("h3"), detail = document.createElement("p"), reason = document.createElement("p"); card.className = "admin-record-card"; title.textContent = item.action; detail.textContent = `${item.adminId} · ${item.adminRole || "Admin"} · ${item.targetId} · ${new Date(item.timestamp).toLocaleString()}`; reason.textContent = item.reason || "No reason recorded"; card.append(title, detail, reason); list.append(card); });
  }
  [search, category, from, to].forEach(input => input.addEventListener(input === search ? "input" : "change", render));
  window.addEventListener("storage", event => { if (event.key === state.keys.audit) render(); }); render();
});
