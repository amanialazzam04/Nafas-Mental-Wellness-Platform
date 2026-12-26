"use strict";
(() => {
  let language = "ar";
  let initialized = false;
  let observer;
  const dictionary = window.NafasPersonalTranslations || {};
  const sourceTitle = document.title;
  const textState = new WeakMap();
  const attributeState = new WeakMap();
  const normalize = value => value.replace(/\s+/g, " ").trim();
  const normalizedDictionary = new Map(Object.entries(dictionary).map(([key, value]) => [normalize(key), value]));

  function getLanguage() {
    return language;
  }

  function translate(value) {
    if (getLanguage() === "en") return value;
    const source = normalize(value);
    if (normalizedDictionary.has(source)) return normalizedDictionary.get(source);

    let match = source.match(/^(.+?) would like to connect\. Nothing is shared unless you accept and choose a category\.$/);
    if (match) return `${match[1]} يرغب في التواصل معك. لن تتم مشاركة أي معلومات إلا بعد قبولك واختيار فئة.`;
    match = source.match(/^Preferred date: (.+)$/);
    if (match) return `التاريخ المفضل: ${match[1]}`;
    match = source.match(/^Preferred time: (.+)$/);
    if (match) return `الوقت المفضل: ${match[1]}`;
    match = source.match(/^Format: (.+)$/);
    if (match) return `طريقة الجلسة: ${translate(match[1])}`;
    match = source.match(/^Additional notes: (.+)$/);
    if (match) return `ملاحظات إضافية: ${match[1]}`;
    match = source.match(/^Your interest in [“"](.+?)[”"] has been noted for this demo\. No real session has been booked\.$/);
    if (match) return `سُجّل اهتمامك بـ«${match[1]}» لهذا العرض فقط. لم يتم حجز جلسة فعلية.`;
    match = source.match(/^Demo request prepared for (.+) at (.+)\. No booking has been submitted or confirmed\.$/);
    if (match) return `تم إعداد طلب تجريبي ليوم ${match[1]} الساعة ${match[2]}. لم يُرسل أي حجز ولم يتم تأكيده.`;
    match = source.match(/^(\d+) of (\d+) completed$/);
    if (match) return `اكتمل ${match[1]} من ${match[2]}`;
    match = source.match(/^(\d+) activities$/);
    if (match) return `${match[1]} أنشطة`;
    match = source.match(/^(\d+) entr(?:y|ies)$/);
    if (match) return `${match[1]} تدوينات`;
    match = source.match(/^(\d+) unread$/);
    if (match) return `${match[1]} غير مقروء`;
    match = source.match(/^(\d+) accepted connections\. Sharing is managed in your profile\.$/);
    if (match) return `${match[1]} اتصالات مقبولة. تُدار المشاركة من ملفك الشخصي.`;
    match = source.match(/^Request (\d+) · Your decision: (Agreed|Declined|Withdrawn|No decision) · Other party: (Agreed|Declined|Withdrawn|No decision)$/);
    if (match) return `الطلب ${match[1]} · قرارك: ${translate(match[2])} · قرار الطرف الآخر: ${translate(match[3])}`;
    match = source.match(/^(Enabled|Revoked) · (\d{4}-\d{2}-\d{2} \d{2}:\d{2} UTC)$/);
    if (match) return `${translate(match[1])} · ${match[2]}`;
    match = source.match(/^(\d+) entries stored in this browser\.$/);
    if (match) return `تم حفظ ${match[1]} تدوينات في هذا المتصفح.`;
    match = source.match(/^(\d+) entry stored in this browser\.$/);
    if (match) return `تم حفظ تدوينة واحدة في هذا المتصفح.`;
    match = source.match(/^Your message may mean you need immediate support\.$/);
    if (match) return "قد تعني رسالتك أنك بحاجة إلى دعم فوري.";
    return value;
  }

  function isIgnored(element) {
    return !element || Boolean(element.closest(
      "script,style,noscript,input,textarea,[data-i18n-ignore],.chat-message.user .message-bubble,.journal-entry-copy"
    ));
  }

  function renderText(node) {
    if (!node?.parentElement || isIgnored(node.parentElement) || !node.nodeValue.trim()) return;
    let state = textState.get(node);
    if (!state) state = { source: node.nodeValue, rendered: null };
    else if (node.nodeValue !== state.rendered) state.source = node.nodeValue;
    let output = translate(state.source);
    if (output !== state.source) {
      output = (state.source.match(/^\s*/)?.[0] || "") + output + (state.source.match(/\s*$/)?.[0] || "");
    }
    state.rendered = output;
    textState.set(node, state);
    if (node.nodeValue !== output) node.nodeValue = output;
  }

  function renderAttribute(element, name) {
    if (element.closest("script,style,noscript,[data-i18n-ignore],.chat-message.user .message-bubble,.journal-entry-copy")) return;
    let state = attributeState.get(element);
    if (!state) { state = {}; attributeState.set(element, state); }
    const current = element.getAttribute(name);
    if (current === null) return;
    if (current !== state[name]?.rendered) state[name] = { source: current, rendered: null };
    const output = translate(state[name].source);
    state[name].rendered = output;
    if (current !== output) element.setAttribute(name, output);
  }

  function scan(root = document.body) {
    if (!root) return;
    if (root.nodeType === Node.TEXT_NODE) { renderText(root); return; }
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let node;
    while ((node = walker.nextNode())) renderText(node);
    if (root.nodeType === Node.ELEMENT_NODE && root.matches("[placeholder],[title],[aria-label],[alt]")) {
      ["placeholder", "title", "aria-label", "alt"].forEach(name => renderAttribute(root, name));
    }
    root.querySelectorAll?.("[placeholder],[title],[aria-label],[alt]").forEach(element => {
      ["placeholder", "title", "aria-label", "alt"].forEach(name => renderAttribute(element, name));
    });
  }

  function addLanguageSwitch() {
    const host = document.querySelector("[data-language-switch-host]") ||
      document.querySelector(".page-header,.topbar,.dashboard-header,header");
    if (!host || host.querySelector(".personal-language-switch")) return;
    const switcher = document.createElement("div");
    switcher.className = "personal-language-switch";
    switcher.setAttribute("role", "group");
    switcher.setAttribute("aria-label", "Language");
    switcher.innerHTML = '<button type="button" data-lang="ar" aria-label="العربية">AR</button><span aria-hidden="true">/</span><button type="button" data-lang="en" aria-label="English">EN</button>';
    switcher.addEventListener("click", event => {
      const button = event.target.closest("button[data-lang]");
      if (button) setLanguage(button.dataset.lang);
    });
    host.append(switcher);
  }

  function setLanguage(value) {
    const next = value === "en" || value === "English" ? "en" : "ar";
    if (initialized && next === language) return;
    language = next;
    initialized = true;
    observer?.disconnect();
    try {
    document.documentElement.lang = language;
    document.documentElement.dir = language === "ar" ? "rtl" : "ltr";
    document.body.classList.add("personal-portal");
    document.body.classList.toggle("personal-portal--rtl", language === "ar");
    document.body.lang = language;
    document.body.dir = language === "ar" ? "rtl" : "ltr";
    document.title = translate(sourceTitle);
    scan();
    document.querySelectorAll(".personal-language-switch button").forEach(button => {
      const active = button.dataset.lang === language;
      button.classList.toggle("active", active);
      button.setAttribute("aria-pressed", String(active));
    });
    const select = document.getElementById("language-select");
    if (select) {
      const option = [...select.options].find(item => item.value.toLowerCase() === (language === "en" ? "english" : "arabic") || item.value === language);
      if (option) select.value = option.value;
    }
    } finally {
      observer?.observe(document.body, { subtree: true, childList: true, characterData: true });
    }
    window.dispatchEvent(new CustomEvent("nafas:languagechange", { detail: { language } }));
  }

  window.NafasPersonalI18n = { getLanguage, setLanguage, t: translate, scan };
  document.addEventListener("DOMContentLoaded", () => {
    document.body.classList.add("personal-portal");
    addLanguageSwitch();
    const server = document.getElementById("personal-server-token");
    const onboarding = document.getElementById("onboarding-form");
    const pending = window.NafasPersonalLanguagePending?.read(server?.dataset.userId);
    setLanguage(pending || server?.dataset.language || onboarding?.dataset.language || "ar");
    const select = document.getElementById("language-select");
    select?.addEventListener("change", () => setLanguage(select.value));
    observer = new MutationObserver(records => {
      observer.disconnect();
      try {
        records.forEach(record => {
          if (record.type === "characterData") renderText(record.target);
          else record.addedNodes.forEach(node => scan(node));
        });
      } finally {
        observer.observe(document.body, { subtree: true, childList: true, characterData: true });
      }
    });
    observer.observe(document.body, { subtree: true, childList: true, characterData: true });
  });
})();
