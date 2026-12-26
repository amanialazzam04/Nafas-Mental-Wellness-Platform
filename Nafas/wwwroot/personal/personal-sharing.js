"use strict";
(function () {
  // Reuse the connection and summary stores already consumed by Family My Loved Ones.
  const requestKey = "nafas.familyConnectionRequests.v1";
  const summaryKey = "nafas.familySharedWellness.v1";
  const moodHistoryKey = "nafas.personalMoodCheckins.demo.v1";

  function readRequests() {
    try {
      const value = JSON.parse(localStorage.getItem(requestKey) || "[]");
      return Array.isArray(value) ? value : [];
    } catch (error) { return []; }
  }
  function writeRequests(value) {
    try { localStorage.setItem(requestKey, JSON.stringify(value)); return true; }
    catch (error) { return false; }
  }
  function readSummaries() {
    // Family summaries are no longer cached in browser storage. Server permission checks are authoritative.
    return {};
  }
  function writeSummaries(value) {
    return false;
  }
  function activeUser() {
    try {
      const value = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null");
      return value && value.role === "user" ? value : null;
    } catch (error) { return null; }
  }
  function currentMood() {
    try { return sessionStorage.getItem("nafas.lastMood.v1") || ""; }
    catch (error) { return ""; }
  }
  function weeklyMoodSummary() {
    try {
      const user = activeUser();
      if (!user || !user.email) return "";
      const personalHistory = window.NafasPersonalState?.read("moodHistory", null);
      const entries = Array.isArray(personalHistory) ? personalHistory : JSON.parse(localStorage.getItem(moodHistoryKey) || "[]");
      if (!Array.isArray(entries)) return "";
      const cutoff = Date.now() - 7 * 24 * 60 * 60 * 1000;
      const recent = entries.filter(function (entry) {
        const time = Date.parse(entry && entry.timestamp);
        return entry && typeof entry.mood === "string" && entry.userEmail === user.email && Number.isFinite(time) && time >= cutoff;
      });
      if (!recent.length) return "";
      const counts = {};
      recent.forEach(function (entry) { counts[entry.mood] = (counts[entry.mood] || 0) + 1; });
      const distribution = Object.entries(counts).map(function (item) { return item[0] + ": " + item[1]; }).join(", ");
      return "Past 7 days: " + recent.length + " check-ins. Mood labels: " + distribution + ".";
    } catch (error) { return ""; }
  }
  function currentActivities() {
    try {
      const user = activeUser();
      const state = window.NafasPersonalState;
      if (!user || !state || state.userId() !== String(user.email).trim().toLowerCase()) return null;
      const days = state.read("wellnessDays", {}), ids = ["water", "movement", "rest", "connection", "enjoyment"];
      if (!days || typeof days !== "object" || Array.isArray(days)) return null;
      const cutoff = new Date(); cutoff.setHours(0, 0, 0, 0); cutoff.setDate(cutoff.getDate() - 6);
      const records = Object.entries(days).filter(([day, record]) => /^\d{4}-\d{2}-\d{2}$/.test(day) && new Date(day + "T00:00:00").getTime() >= cutoff.getTime() && record && typeof record === "object");
      if (!records.length) return null;
      let completed = 0, total = 0;
      records.forEach(([, record]) => { const progress = state.progressFor(record, ids); completed += progress.completed; total += progress.total; });
      return { completed, total, daysTracked: records.length, updatedAt: new Date().toISOString(), userEmail: user.email };
    }
    catch (error) { return null; }
  }
  function syncUser(email) {
    return false;
  }
  function saveMood(mood) {
    if (!mood) return;
    try { sessionStorage.setItem("nafas.lastMood.v1", mood); } catch (error) {}
    const user = activeUser();
    if (user) syncUser(user.email);
  }
  function saveActivities() {
    const boxes = Array.from(document.querySelectorAll(".daily-task input[type='checkbox']"));
    if (!boxes.length) return;
    const user = activeUser();
    return boxes.filter(function (box) { return box.checked; }).length;
  }

  window.NafasSharing = { requestKey, summaryKey, readRequests, writeRequests, readSummaries, writeSummaries, activeUser, currentMood, weeklyMoodSummary, currentActivities, syncUser, saveMood, saveActivities };
  document.addEventListener("click", function (event) {
    const button = event.target.closest && event.target.closest(".mood-option");
    if (button && document.getElementById("mood-options")) saveMood(button.dataset.mood);
  });
  document.addEventListener("click", function (event) {
    if (!event.target.closest || !event.target.closest("#save-mood")) return;
    const selected = document.querySelector(".mood-option.selected");
    if (selected) saveMood(({ great: "Great", okay: "Okay", low: "Low", anxious: "Anxious" })[selected.dataset.mood] || selected.dataset.mood);
  });
  document.addEventListener("change", function (event) {
    if (event.target.matches && event.target.matches(".daily-task input[type='checkbox']")) saveActivities();
  });
})();
