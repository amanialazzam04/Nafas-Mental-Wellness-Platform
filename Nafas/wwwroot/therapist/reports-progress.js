"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const D = window.TherapistDemo, S = window.NafasTherapistState, view = document.getElementById("reports");
  if (!D || !S || !view) return;
  view.querySelectorAll(".th-report-stats,.th-progress-row,.th-chart,.section-description,.panel").forEach(node => node.remove());
  const filter = document.createElement("label"); filter.className = "form-field"; filter.append(document.createTextNode("Client and date range"));
  const select = document.createElement("select"); select.id = "report-client"; select.add(new Option("Select an authorized client", ""));
  D.clients.filter(client => client.status === "connected" && client.careStatus === "assigned").forEach(client => select.add(new Option(client.name, client.id)));
  const from = document.createElement("input"), to = document.createElement("input"); from.type = to.type = "date"; from.setAttribute("aria-label", "Start date"); to.setAttribute("aria-label", "End date"); filter.append(select, from, to); view.append(filter);
  const output = document.createElement("section"); output.className = "panel"; output.setAttribute("aria-live", "polite"); view.append(output);
  function readJson(key, fallback) { try { const value = JSON.parse(localStorage.getItem(key) || "null"); return value ?? fallback; } catch (_) { return fallback; } }
  function renderWellness(client) {
    const email = String(client.email || client.personalEmail || "").trim().toLowerCase();
    if (!email) return null;
    const active = S.activeAccount(), relationships = readJson("nafas.therapistAssignments.v1", []);
    const relationship = (Array.isArray(relationships) ? relationships : []).find(row => row?.personalEmail === email && row.therapistEmail === active?.email && row.status === "assigned");
    if (!S.canViewWellness(relationship, active?.email)) return null;
    const personalPrefix = `nafas.personal.v1:${email}:`;
    const range=from.value||to.value?{from:from.value||to.value,to:to.value||from.value}:null;
    return S.wellnessSummary(relationship, active.email, readJson(personalPrefix + "moodHistory", []), readJson(personalPrefix + "wellnessDays", {}), Date.now(), range);
  }
  function render() {
    output.replaceChildren();
    const client = D.clients.find(row => row.id === select.value && row.status === "connected" && row.careStatus === "assigned");
    if (!client) { output.textContent = "Select an authorized client to view session attendance. Wellness information requires separate current permission."; return; }
    const rows = D.sessions.filter(row => row.clientId === client.id && (!from.value || row.date >= from.value) && (!to.value || row.date <= to.value)).sort((a,b) => (a.date + a.time).localeCompare(b.date + b.time));
    const heading = document.createElement("h2"); heading.textContent = client.name + " · session summary"; output.append(heading);
    const done = rows.filter(row => row.status === "completed"), upcoming = rows.filter(row => ["scheduled", "confirmed"].includes(row.status));
    [["Completed sessions", done.length], ["Upcoming sessions", upcoming.length], ["Cancelled or no-show", rows.filter(row => ["cancelled", "no-show"].includes(row.status)).length]].forEach(([label,value]) => { const p = document.createElement("p"); p.textContent = `${label}: ${value}`; output.append(p); });
    if (!rows.length) { const p = document.createElement("p"); p.textContent = "No session records in this date range."; output.append(p); }
    const list = document.createElement("ul"); rows.forEach(row => { const item = document.createElement("li"); item.textContent = `${row.date} ${row.time} · ${row.label} · ${row.status}`; list.append(item); }); output.append(list);
    const wellness = renderWellness(client), summary = document.createElement("section"); summary.className = "th-wellness-summary";
    const title = document.createElement("h3"); title.textContent = "Shared wellness summary"; summary.append(title);
    if (wellness) {
      const p = document.createElement("p"); p.textContent = `Self-reported mood check-ins (${wellness.rangeStart || "past 7 days"} to ${wellness.rangeEnd || "today"}): ${wellness.moodEntries}.`; summary.append(p);
      const counts = document.createElement("p"); counts.textContent = `Mood labels: ${Object.entries(wellness.moodCounts).map(([mood,count]) => `${mood} ${count}`).join(", ") || "No shared check-ins"}.`; summary.append(counts);
      const activity = document.createElement("p"); activity.textContent = `Wellness activity progress: ${wellness.activitiesCompleted} of ${wellness.activitiesTotal} marked activities across ${wellness.activityDays} days.`; summary.append(activity);
      const context = document.createElement("p"); context.className = "field-hint"; context.textContent = "This is self-reported activity only. It is not a diagnosis or proof of recovery. Access is rechecked when this report refreshes."; summary.append(context);
    } else { const p = document.createElement("p"); p.textContent = "No current therapist-specific wellness permission is available. Family sharing permissions do not grant therapist access."; summary.append(p); }
    output.append(summary);
  }
  select.addEventListener("change", render); from.addEventListener("change", render); to.addEventListener("change", render);
  window.addEventListener("storage", event => { if (event.key === "nafas.therapistAssignments.v1" || event.key?.startsWith("nafas.personal.v1:")) render(); });
  window.addEventListener("nafas:wellness-permission-change", render);
  window.addEventListener("nafas:therapist-languagechange", render); render();
});
