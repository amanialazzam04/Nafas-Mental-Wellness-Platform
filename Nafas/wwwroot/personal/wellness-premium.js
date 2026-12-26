"use strict";
(() => {
  const tr = s => window.NafasPersonalI18n?.t(s) || s;
  const language = () => window.NafasPersonalI18n?.getLanguage() === "ar" ? "ar-JO" : "en-GB";
  const el = id => document.getElementById(id);
  const activityNames = {water:"Water",movement:"Movement",rest:"Rest",connection:"Connection",enjoyment:"Enjoyment"};
  const historyRows = new WeakMap();
  const charts = { counts:null };
  const messages = new Map();
  function setMessage(id, key) {
    if (key) messages.set(id,key); else messages.delete(id);
    const node = el(id);
    if (node) node.textContent = key ? tr(key) : "";
  }
  function date(value, time) {
    if (!value) return "";
    const iso = value.includes("T") ? value + (/Z$|[+-]\d\d:\d\d$/.test(value) ? "" : "Z") : value + "T12:00:00Z";
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return "";
    return new Intl.DateTimeFormat(language(), {timeZone:"Asia/Amman",dateStyle:"medium",...(time ? {timeStyle:"short"} : {})}).format(d);
  }
  function historyItem(row, action, item = document.createElement("li")) {
    historyRows.set(item, [row,action]);
    item.replaceChildren();
    const label = document.createElement("span");
    label.textContent = action === "MoodHistory" ? tr(row.moodValue) + " · " + date(row.recordedAt,true) :
      tr(activityNames[row.activityName] || row.activityName) + " · " + date(row.activityDate,false) + " · " + tr(row.isCompleted ? "Completed" : "Not completed");
    item.append(label);
    if (action === "MoodHistory" && row.reflection) {
      const note = document.createElement("p");
      note.dir = "auto"; note.dataset.i18nIgnore = ""; note.textContent = row.reflection; item.append(note);
    }
    return item;
  }
  function chart(counts) {
    charts.counts = counts;
    messages.delete("mood-summary-results");
    const root = el("mood-summary-chart"), status = el("mood-summary-results");
    if (!root || !status) return;
    root.replaceChildren();
    status.textContent = counts.length ? "" : tr("No mood check-ins saved yet.");
    const max = Math.max(1,...counts.map(c => c.count));
    for (const name of ["Great","Good","Okay","Low","Anxious"]) {
      const count = counts.find(c => c.mood === name)?.count || 0;
      const row = document.createElement("div"); row.className = "well-count-row";
      const label = document.createElement("span"); label.textContent = tr(name);
      const track = document.createElement("span"); track.className = "well-count-track"; track.setAttribute("aria-hidden","true");
      const fill = document.createElement("i"); fill.style.width = (count / max * 100) + "%"; track.append(fill);
      const value = document.createElement("span"); value.textContent = new Intl.NumberFormat(language()).format(count);
      row.append(label,track,value); root.append(row);
    }
  }
  let latestRow;
  function latest(row) {
    latestRow = row;
    const root = el("well-latest");
    if (!root || !row) return;
    root.hidden = false;
    el("well-latest-value").textContent = tr(row.mood) + " · " + date(row.recordedAt,true);
  }
  window.NafasWellnessPresentation = { historyItem, chart, latest, setMessage };
  document.addEventListener("DOMContentLoaded", () => {
    const button = el("breathing-button"), circle = el("breathing-circle"), text = el("breathing-text");
    let running = false, timer, currentPhase = 0;
    const phases = [["inhale","Breathe in",4000],["pause","Pause if comfortable",2000],["exhale","Breathe out",6000]];
    function phase(index) {
      if (!running) return;
      currentPhase = index;
      const [state,label,duration] = phases[index];
      circle.dataset.phase = state; text.textContent = tr(label);
      timer = setTimeout(() => phase((index + 1) % phases.length),duration);
    }
    button?.addEventListener("click", () => {
      running = !running; clearTimeout(timer);
      button.setAttribute("aria-pressed",String(running));
      button.textContent = tr(running ? "Stop exercise" : "Start breathing");
      if (running) phase(0);
      else { circle.dataset.phase = "idle"; text.textContent = tr("Breathe gently at your own pace. Stop whenever you need to."); }
    });
    window.addEventListener("nafas:languagechange", () => {
      messages.forEach((key,id) => { const node = el(id); if (node) node.textContent = tr(key); });
      if (button && text) {
        button.textContent = tr(running ? "Stop exercise" : "Start breathing");
        text.textContent = tr(running ? phases[currentPhase][1] : "Breathe gently at your own pace. Stop whenever you need to.");
      }
      document.querySelectorAll("#private-mood-history li, #private-activity-history li").forEach(item => {
        const row = historyRows.get(item); if (row) historyItem(row[0],row[1],item);
      });
      if (charts.counts) chart(charts.counts);
      if (latestRow) latest(latestRow);
    });
    const form = el("mood-summary-form");
    form?.addEventListener("submit", event => {
      const from = form.elements.from.value, through = form.elements.through.value;
      const today = new Intl.DateTimeFormat("en-CA",{timeZone:"Asia/Amman",year:"numeric",month:"2-digit",day:"2-digit"}).formatToParts(new Date());
      const parts = Object.fromEntries(today.map(p => [p.type,p.value]));
      const current = parts.year + "-" + parts.month + "-" + parts.day;
      const earliest = new Date(Date.parse(current + "T00:00:00Z") - 366 * 86400000).toISOString().slice(0,10);
      if (from > through || through > current || from < earliest) {
        event.preventDefault(); event.stopImmediatePropagation();
        el("mood-summary-chart").replaceChildren(); charts.counts = null;
        setMessage("mood-summary-results","Choose a valid date range ending no later than today and starting within the past 366 days.");
      }
    },true);
  });
})();
