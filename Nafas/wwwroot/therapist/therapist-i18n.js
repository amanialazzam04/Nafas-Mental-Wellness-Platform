"use strict";
(() => {
  const storageKey = "nafas.therapistLanguage.v1";
  const dictionary = window.NafasTherapistTranslations || {};
  const normalized = new Map(Object.entries(dictionary).map(([key, value]) => [key.replace(/\s+/g, " ").trim(), value]));
  const textState = new WeakMap();
  const attributeState = new WeakMap();
  let language;
  try {
    const stored = localStorage.getItem(storageKey) || localStorage.getItem("nafas.familyLanguage.v1");
    language = stored === "en" ? "en" : "ar";
    localStorage.setItem(storageKey, language);
  } catch (_) { language = "ar"; }

  function t(value) {
    if (language === "en") return value;
    const key = String(value).replace(/\s+/g, " ").trim();
    if (normalized.has(key)) return normalized.get(key);
    const dynamic = key.match(/^(\d+) open in this sample$/);
    if (dynamic) return `${dynamic[1]} مفتوحة في هذه العينة`;
    const request = key.match(/^Fictional request - preferred (.+)$/);
    if (request) return `طلب افتراضي - الموعد المفضل ${request[1]}`;
    const proposed = key.match(/^Proposed time preview: (.+) at (.+)\. Not sent to a user\.$/);
    if (proposed) return `معاينة الموعد المقترح: ${proposed[1]} الساعة ${proposed[2]}. لم يُرسل إلى مستخدم.`;
    const rescheduled = key.match(/^Reschedule preview: (.+) at (.+)\. Awaiting simulated user confirmation; the current time remains reserved\.$/);
    if (rescheduled) return `معاينة تغيير الموعد: ${rescheduled[1]} الساعة ${rescheduled[2]}. بانتظار محاكاة تأكيد المستخدم؛ ما زال الموعد الحالي محجوزاً.`;
    const task = key.match(/^(.+) priority - fictional task$/);
    if (task) return `${t(task[1])} - مهمة افتراضية`;
    const sample = key.match(/^(.+) - due (.+)$/);
    if (sample) return `${sample[1]} - الموعد ${sample[2]}`;
    const followup = key.match(/^Follow-up: (.+)$/);
    if (followup) return `المتابعة: ${followup[1]}`;
    const due = key.match(/^(.+) · due (.+)$/);
    if (due) return `${due[1]} · الموعد ${due[2]}`;
    const preferred = key.match(/^Fictional request · preferred (.+)$/);
    if (preferred) return `طلب افتراضي · الموعد المفضل ${preferred[1]}`;
    const status = key.match(/^Application status: (.+)\.$/);
    if (status) return `حالة الطلب: ${t(status[1])}.`;
    const moodSummary = key.match(/^Self-reported mood check-ins \((.+) to (.+)\): (\d+)\.$/);
    if (moodSummary) return `ملخص تسجيلات المزاج المبلغ عنها من ${moodSummary[1]} إلى ${moodSummary[2]}: ${moodSummary[3]}.`;
    const activitySummary = key.match(/^Activity progress: (\d+)\/(\d+) across (\d+) days\.$/);
    if (activitySummary) return `تقدم الأنشطة: ${activitySummary[1]} من ${activitySummary[2]} خلال ${activitySummary[3]} أيام.`;
    const reportActivity = key.match(/^Wellness activity progress: (\d+) of (\d+) marked activities across (\d+) days\.$/);
    if (reportActivity) return `تقدم أنشطة العافية: ${reportActivity[1]} من ${reportActivity[2]} نشاطاً محدداً خلال ${reportActivity[3]} أيام.`;
    const moodLabels = key.match(/^Mood labels: (.*)\.$/);
    if (moodLabels) return `تصنيفات المزاج: ${moodLabels[1]}.`;
    return value;
  }
  function lang() { return language; }
  function renderText(node) {
    if (!node.parentElement || node.parentElement.closest("script,style,noscript,input,textarea,[data-i18n-ignore],[contenteditable=true],#private-message-list,#tickets") || !node.nodeValue.trim()) return;
    let state = textState.get(node);
    if (!state) state = { source: node.nodeValue, output: null };
    else if (node.nodeValue !== state.output) state.source = node.nodeValue;
    const output = t(state.source);
    state.output = output;
    textState.set(node, state);
    if (node.nodeValue !== output) node.nodeValue = output;
  }
  function renderAttribute(element, name) {
    let state = attributeState.get(element);
    if (!state) { state = {}; attributeState.set(element, state); }
    const value = element.getAttribute(name);
    if (value === null) return;
    if (!state[name] || value !== state[name].output) state[name] = { source: value, output: null };
    const output = t(state[name].source);
    state[name].output = output;
    if (value !== output) element.setAttribute(name, output);
  }
  function scan(root = document.body) {
    if (!root) return;
    if (root.nodeType === Node.TEXT_NODE) { renderText(root); return; }
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let node;
    while ((node = walker.nextNode())) renderText(node);
    const attrs = "[placeholder],[title],[aria-label],[alt]";
    if (root.nodeType === Node.ELEMENT_NODE && root.matches(attrs)) ["placeholder", "title", "aria-label", "alt"].forEach(name => renderAttribute(root, name));
    root.querySelectorAll?.(attrs).forEach(el => ["placeholder", "title", "aria-label", "alt"].forEach(name => renderAttribute(el, name)));
  }
  function updateButtons() {
    document.querySelectorAll("[data-therapist-language]").forEach(button => {
      const selected = button.dataset.therapistLanguage === language;
      button.setAttribute("aria-pressed", String(selected));
    });
  }
  function apply() {
    document.documentElement.lang = language;
    document.documentElement.dir = language === "ar" ? "rtl" : "ltr";
    if (document.body) {
      document.body.lang = language;
      document.body.dir = language === "ar" ? "rtl" : "ltr";
    }
    scan();
    updateButtons();
    window.dispatchEvent(new CustomEvent("nafas:therapist-languagechange", { detail: { language } }));
  }
  function setLanguage(value) {
    language = value === "en" ? "en" : "ar";
    try { localStorage.setItem(storageKey, language); } catch (_) {}
    apply();
  }
  function addSwitcher() {
    const host = document.querySelector(".topbar-actions") || document.querySelector(".topbar");
    if (!host || host.querySelector(".therapist-language-switch")) return;
    const group = document.createElement("div");
    group.className = "therapist-language-switch";
    group.setAttribute("role", "group");
    group.setAttribute("aria-label", "Language");
    [["ar", "عربي"], ["en", "EN"]].forEach(([value, label]) => {
      const button = document.createElement("button");
      button.type = "button";
      button.dataset.therapistLanguage = value;
      button.textContent = label;
      button.addEventListener("click", () => setLanguage(value));
      group.appendChild(button);
    });
    host.appendChild(group);
  }
  window.TherapistI18n = { t, lang, setLanguage, scan };
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", () => { addSwitcher(); apply(); });
  else { addSwitcher(); apply(); }
  const observer = new MutationObserver(records => records.forEach(record => {
    if (record.type === "characterData") renderText(record.target);
    else record.addedNodes.forEach(node => scan(node));
  }));
  observer.observe(document.documentElement, { subtree: true, childList: true, characterData: true });
})();
