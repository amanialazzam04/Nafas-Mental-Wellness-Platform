"use strict";
document.addEventListener("DOMContentLoaded", async () => {
  const root = document.querySelector(".fp-checks"), api = window.NafasFamilyPersistence;
  if (!root || !api) return;
  const keys = ["water", "rest", "walk", "enjoyment", "connection"];
  let saved = new Map();
  const rows = [...root.querySelectorAll("label")].map((label, i) => {
    const wrap = document.createElement("div"), checkbox = label.querySelector("input");
    label.before(wrap); wrap.append(label);
    const toggle = document.createElement("button"); toggle.type = "button"; toggle.className = "fp-link";
    wrap.append(toggle); return { key: keys[i], checkbox, toggle };
  });
  const ar = () => document.documentElement.lang === "ar";
  function render() {
    rows.forEach(({ key, checkbox, toggle }) => {
      const row = saved.get(key);
      checkbox.disabled = !row; checkbox.checked = !!row?.completedAtUtc;
      toggle.textContent = row ? (ar() ? "حذف من المحفوظات" : "Remove saved") : (ar() ? "حفظ النشاط" : "Save activity");
    });
  }
  async function reload() {
    const data = await api.load(); saved = new Map(data.care.map(x => [x.activityKey, x])); render();
  }
  rows.forEach(({ key, checkbox, toggle }) => {
    toggle.disabled = checkbox.disabled = true;
    toggle.addEventListener("click", async () => {
      toggle.disabled = true;
      try { await api.post("UpdateFamilyCare", { activityKey: key, operation: saved.has(key) ? "delete" : "save" }); await reload(); }
      catch (_) { api.message(); }
      finally { toggle.disabled = false; }
    });
    checkbox.addEventListener("change", async () => {
      checkbox.disabled = true;
      try { await api.post("UpdateFamilyCare", { activityKey: key, operation: checkbox.checked ? "complete" : "uncomplete" }); await reload(); }
      catch (_) { api.message(); render(); }
    });
  });
  window.addEventListener("nafas:language-change", render);
  try { await reload(); rows.forEach(x => x.toggle.disabled = false); } catch (_) { api.message(); }
});

