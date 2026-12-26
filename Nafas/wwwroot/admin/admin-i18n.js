"use strict";
(() => {
  const dictionary = window.NafasAdminTranslations || {};
  const sourceTitle = document.title;
  const normalize = value => String(value).replace(/\s+/g, " ").trim();
  const translations = new Map(Object.entries(dictionary).map(([key, value]) => [normalize(key), value]));
  const textState = new WeakMap(), attributeState = new WeakMap();
  let language = "ar";
  language = document.querySelector("#admin-antiforgery")?.dataset.language === "en" ? "en" : "ar";
  let savedLanguage = language, savingLanguage = false;
  const locale = () => language === "ar" ? "ar-JO" : "en-US";

  const bilingual = {
      "Demo financial environment — no real money / بيئة مالية تجريبية": ["Demo financial environment — no real money", "بيئة مالية تجريبية، دون أموال حقيقية"],
      "Late refund review / مراجعة الاسترداد المتأخر": ["Late refund review", "مراجعة الاسترداد المتأخر"],
      "Demo only — no real money / تجريبي فقط": ["Demo only — no real money", "تجريبي فقط، دون أموال حقيقية"],
      "Reported message / الرسالة المبلغ عنها": ["Reported message", "الرسالة المبلغ عنها"],
      "Review reported message / مراجعة الرسالة المبلغ عنها": ["Review reported message", "مراجعة الرسالة المبلغ عنها"]
  };
  function t(value) {
    const source = normalize(value);
    if (bilingual[source]) return bilingual[source][language === "ar" ? 1 : 0];
    if (language === "en") return value;
    if (translations.has(source)) return translations.get(source);
    let match = source.match(/^Preview ready for (.+) \((.+)\)\. Nothing was saved\.$/);
    if (match) return `المعاينة جاهزة لـ ${match[1]} (${match[2]}). لم يُحفظ أي شيء.`;
    match = source.match(/^(Consultation|Session|Subscription): (.+)$/);
    if (match) return ({Consultation:"الاستشارة",Session:"الجلسة",Subscription:"الاشتراك"})[match[1]] + ": " + t(match[2]);
    match = source.match(/^Notifications \((\d+)\)$/);
    if (match) return "الإشعارات (" + match[1] + ")";
    match = source.match(/^(.+) requested a connection with (.+)$/);
    if (match) return `${match[1]} طلب الاتصال بـ ${match[2]}`;
    match = source.match(/^Therapist application: (.+)$/);
    if (match) return `طلب المعالج: ${t(match[1])}`;
    match = source.match(/^Status: (.+)$/);
    if (match) return `الحالة: ${t(match[1])}`;
    match = source.match(/^Promotion status: (.+)$/);
    if (match) return `حالة الترويج: ${t(match[1])}`;
    match = source.match(/^Expires: (.+)$/);
    if (match) return `ينتهي في: ${match[1]}`;
    match = source.match(/^Personal User: (.+)$/);
    if (match) return `المستخدم الشخصي: ${match[1]}`;
    match = source.match(/^Family member: (.+)$/);
    if (match) return `فرد العائلة: ${match[1]}`;
    match = source.match(/^Admin note: (.+)$/);
    if (match) return `ملاحظة الإدارة: ${match[1]}`;
    match = source.match(/^Consented categories: (.+)$/);
    if (match) return `الفئات الموافق عليها: ${match[1].split(", ").map(item => t(item)).join("، ")}`;
    return value;
  }
  function formatNumber(value) { return new Intl.NumberFormat(locale()).format(Number(value)); }
  function ignored(node) {
    return !node || Boolean(node.closest("script,style,noscript,input,textarea,[data-i18n-ignore],[contenteditable=true]"));
  }
  function renderText(node) {
    if (!node.parentElement || ignored(node.parentElement) || !node.nodeValue.trim()) return;
    // Options without an explicit value otherwise submit their translated label.
    const option = node.parentElement.closest("option");
    if (option && !option.hasAttribute("value")) option.value = option.textContent;
    let state = textState.get(node);
    if (!state) state = { source: node.nodeValue, output: null };
    else if (node.nodeValue !== state.output) state.source = node.nodeValue;
    const output = t(state.source);
    state.output = output; textState.set(node, state);
    if (node.nodeValue !== output) node.nodeValue = output;
  }
  function renderAttribute(element, name) {
    let state = attributeState.get(element);
    if (!state) { state = {}; attributeState.set(element, state); }
    const current = element.getAttribute(name);
    if (current === null) return;
    if (!state[name] || current !== state[name].output) state[name] = { source: current, output: null };
    const output = t(state[name].source); state[name].output = output;
    if (current !== output) element.setAttribute(name, output);
  }
  function scan(root = document.body) {
    if (!root) return;
    if (root.nodeType === Node.TEXT_NODE) { renderText(root); return; }
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let node;
    while ((node = walker.nextNode())) renderText(node);
    const attrs = "[placeholder],[title],[aria-label],[alt]";
    if (root.nodeType === Node.ELEMENT_NODE && root.matches(attrs)) ["placeholder", "title", "aria-label", "alt"].forEach(name => renderAttribute(root, name));
    root.querySelectorAll?.(attrs).forEach(element => ["placeholder", "title", "aria-label", "alt"].forEach(name => renderAttribute(element, name)));
  }
  function updateSwitcher() {
    document.querySelectorAll("[data-admin-language]").forEach(button => {
      const selected = button.dataset.adminLanguage === language;
      button.setAttribute("aria-pressed", String(selected));
    });
  }
  function apply() {
    document.documentElement.lang = language; document.documentElement.dir = language === "ar" ? "rtl" : "ltr";
    if (document.body) { document.body.lang = language; document.body.dir = language === "ar" ? "rtl" : "ltr"; }
    document.title = t(sourceTitle);
    scan(); updateSwitcher();
    window.dispatchEvent(new CustomEvent("nafas:admin-languagechange", { detail: { language, locale: locale() } }));
  }
  async function setLanguage(value) {
    const selected = value === "en" ? "en" : "ar";
    const token=document.querySelector('#admin-antiforgery input[name="__RequestVerificationToken"]')?.value;
    if(!token || selected === language)return;
    language=selected;apply();
    if(savingLanguage)return;
    savingLanguage=true;
    try {
      while(savedLanguage !== language) {
        const next=language;
        const response=await fetch("/Admin/SetAdminLanguage",{method:"POST",keepalive:true,body:new URLSearchParams({language:next,__RequestVerificationToken:token})});
        if(!response.ok||response.redirected)throw Error("Language preference was not saved");
        savedLanguage=next;
      }
    } catch (_) {
      language=savedLanguage;apply();
    } finally { savingLanguage=false; }
  }
  function addSwitcher() {
    const host = document.querySelector(".topbar-actions");
    if (!host || host.querySelector(".admin-language-switch")) return;
    const group = document.createElement("div"); group.className = "admin-language-switch"; group.setAttribute("role", "group"); group.setAttribute("aria-label", "Language");
    [["ar", "AR"], ["en", "EN"]].forEach(([value, label]) => {
      const button = document.createElement("button"); button.type = "button"; button.dataset.adminLanguage = value; button.textContent = label;
      button.addEventListener("click", () => setLanguage(value).catch(() => {})); group.append(button);
    });
    host.append(group);
  }
  window.NafasAdminI18n = { t, getLanguage: () => language, getLocale: locale, setLanguage, formatNumber, scan };
  function initialize() {
    addSwitcher(); apply();
    new MutationObserver(records => records.forEach(record => {
      if (record.type === "characterData") renderText(record.target);
      else record.addedNodes.forEach(node => scan(node));
    })).observe(document.body, { subtree: true, childList: true, characterData: true });
  }
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initialize, { once: true }); else initialize();
})();
