"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const el = id => document.getElementById(id);
  const token = document.querySelector("#personal-server-token input")?.value;
  if (!token) return;
  const eligible = el("personal-server-token").dataset.aiEligible === "true";
  const form = el("chat-form"), input = el("message-input"), list = el("conversation-list");
  const messages = el("chat-messages");
  let current = null, mode = null, granted = false, version = null, busy = false, requestId = null;
  let consentTexts = null, pendingKey = null, pendingFingerprint = null;
  let statusKey = "", sessions = [], consentBusy = false, consentKnown = false, consentError = false;
  const words = {
    description: ["Local development. Choose a support mode. AI offers general support without diagnosis or treatment. Conversations are saved to your account. An acknowledged, explicit safety signal may create a limited internal alert.", "تطوير محلي. اختر نمط الدعم. يقدم الذكاء الاصطناعي دعمًا عامًا دون تشخيص أو علاج. تُحفظ المحادثات في حسابك. قد تنشئ إشارة سلامة صريحة بعد الإقرار تنبيهًا داخليًا محدودًا."],
    consentTitle: ["Personal AI processing consent", "الموافقة على معالجة دعم الذكاء الاصطناعي"],
    consentText: ["With your consent, the local model processes your message and recent messages in this conversation. Approved replies and messages are saved to your account. AI cannot diagnose, prescribe or contact help. Consent is optional and can be withdrawn. Withdrawal suppresses pending results where possible and cannot recall data already processed or delivered. Other services remain available.", "بموافقتك يعالج النموذج المحلي رسالتك والرسائل الأخيرة في هذه المحادثة. تُحفظ الرسائل والردود المقبولة في حسابك. لا يستطيع النموذج التشخيص أو وصف العلاج أو الاتصال بالمساعدة. الموافقة اختيارية ويمكن سحبها. يحجب السحب النتائج الجارية قدر الإمكان ولا يسترجع ما عولج أو عُرض بالفعل. تبقى الخدمات الأخرى متاحة."],
    agree: ["I agree to this processing", "أوافق على هذه المعالجة"],
    grant: ["Grant consent", "منح الموافقة"],
    withdraw: ["Withdraw consent", "سحب الموافقة"],
    active: ["Consent granted.", "تم منح الموافقة."],
    missing: ["Consent is required for AI replies.", "الموافقة مطلوبة لردود الذكاء الاصطناعي."],
    expired: ["A valid subscription or trial is required. Your history remains available.", "يلزم اشتراك أو تجربة سارية. يبقى سجل محادثاتك متاحًا."],
    mode: ["Choose a support mode first.", "اختر نمط الدعم أولًا."],
    waiting: ["Waiting for a local response…", "بانتظار الرد المحلي…"],
    cancel: ["Cancel request", "إلغاء الطلب"],
    cancelled: ["Request cancelled.", "أُلغي الطلب."],
    unavailable: ["The local model is unavailable. Please try again later.", "النموذج المحلي غير متاح. حاول لاحقًا."],
    modelBusy: ["The local model is busy. Please try again shortly.", "النموذج المحلي مشغول. حاول مجددًا بعد قليل."],
    timeout: ["The request timed out.", "انتهت مهلة الطلب."],
    incomplete: ["The response was incomplete and was not saved.", "الرد غير مكتمل ولم يُحفظ."],
    fallback: ["Predefined safety guidance", "إرشاد سلامة محدد مسبقًا"],
    generated: ["Local AI response", "رد النموذج المحلي"],
    you: ["You", "أنت"],
    notice: ["Local AI is not an emergency or monitoring service. Safety guidance is provided separately.", "الذكاء الاصطناعي المحلي ليس خدمة طوارئ أو مراقبة. يُقدّم إرشاد السلامة بصورة مستقلة."],
    safetyDescription: ["Simple guidance is not a risk assessment. Only explicitly submitted text is checked. An acknowledged safety signal may create an internal alert. If you may be in immediate danger, contact local emergency services or someone you trust.", "الإرشاد البسيط ليس تقييمًا للخطر. يُفحص النص المرسل صراحةً فقط. قد تنشئ إشارة سلامة بعد الإقرار تنبيهًا داخليًا. إذا كنت في خطر فوري، تواصل مع الطوارئ المحلية أو شخص تثق به."],
    safetyLink: ["Safety & Crisis Guidance", "إرشادات السلامة والأزمات"],
    historyStatus: ["Private text history", "سجل نصي خاص"],
    subscription: ["View subscription", "عرض الاشتراك"],
    error: ["Could not complete the request. Please try again.", "تعذر إكمال الطلب. حاول مجددًا."],
    consentError: ["Could not verify consent. Refresh the page and try again.", "تعذر التحقق من الموافقة. حدّث الصفحة وحاول مجددًا."],
    saved: ["Conversation updated.", "تم تحديث المحادثة."],
    duplicate: ["This request was already received. Refreshing history.", "تم استلام هذا الطلب سابقًا. يجري تحديث السجل."],
    status: ["Local development", "تطوير محلي"]
  };
  const lang = () => window.NafasPersonalI18n?.getLanguage() === "en" ? "en" : "ar";
  const t = key => words[key]?.[lang() === "en" ? 0 : 1] || "";
  function label(id, key) {
    const node = el(id);
    if (node) { node.dataset.i18nIgnore = ""; node.textContent = t(key); }
  }
  const cancel = document.createElement("button");
  cancel.type = "button"; cancel.className = "outline-button"; cancel.hidden = true;
  cancel.dataset.i18nIgnore = ""; form.append(cancel);
  function render() {
    [["local-ai-description","description"],["ai-consent-title","consentTitle"],
     ["ai-consent-label","agree"],
     ["ai-consent-grant","grant"],["ai-consent-withdraw","withdraw"],
     ["ai-consent-status",consentError ? "consentError" : granted ? "active" : "missing"]].forEach(([id,key]) => label(id,key));
    el("ai-consent-status").classList.toggle("is-granted", consentKnown && granted && !consentError);
    if (consentTexts) el("ai-consent-description").textContent = consentTexts[lang()];
    label("input-status", statusKey || (!eligible ? "expired" : !consentKnown ? (consentError ? "consentError" : "waiting") : !granted ? "missing" : !mode ? "mode" : "active"));
    if (!window.NafasAiSupportUi) label("assistant-description","status");
    label("local-ai-notice","notice");
    label("personal-safety-description","safetyDescription"); label("personal-safety-link","safetyLink");
    label("personal-history-status","historyStatus"); label("personal-subscription-label","subscription");
    document.querySelectorAll(".message-label[data-label]").forEach(n => n.textContent = t(n.dataset.label));
    const selected = [...document.querySelectorAll("[data-start-mode]")].find(b => b.dataset.startMode === mode);
    if (selected) el("active-mode-name").textContent = selected.textContent.trim();
    cancel.textContent = t("cancel"); cancel.hidden = !busy || !requestId;
    input.disabled = busy || Boolean(sessions.find(s => s.chatSessionId === current)?.endedAt);
    el("send-button").dataset.aiBlocked = String(!eligible || !consentKnown || !granted || !mode || busy);
    document.querySelectorAll("[data-start-mode], #new-chat-button, #conversation-list button, #end-chat-button")
      .forEach(b => b.disabled = busy);
    el("ai-consent-grant").disabled = !eligible || !consentKnown || granted || !el("ai-consent-agree").checked || busy || consentBusy;
    el("ai-consent-withdraw").disabled = !consentKnown || !granted || consentBusy;
    window.NafasAiSupportUi?.sync();
  }
  function status(key) { statusKey = key; render(); }
  async function post(action, fields = {}) {
    const r = await fetch("/Personal/" + action, { method:"POST", cache:"no-store",
      body:new URLSearchParams({...fields, __RequestVerificationToken:token}) });
    if (!r.ok || r.redirected) throw Error();
    return r;
  }
  async function consent() {
    const r = await fetch("/Personal/PersonalAiConsentStatus", {cache:"no-store"});
    if (!r.ok || r.redirected) throw Error();
    const data = await r.json(); granted = data.granted; version = data.version;
    consentKnown = true; consentError = false; statusKey = "";
    consentTexts = { ar:data.textAr, en:data.textEn };
    el("ai-consent-agree").checked = false; render();
  }
  function addMessage(text, key, sentAt) {
    const row = document.createElement("div");
    row.className = "chat-message " + (key ? "assistant" : "user"); row.dataset.i18nIgnore = "";
    const label = document.createElement("span"); label.className = "message-label";
    label.dataset.label = key || "you"; label.textContent = t(label.dataset.label);
    const bubble = document.createElement("div"); bubble.className = "message-bubble"; bubble.dir="auto"; bubble.textContent = text;
    row.append(label, bubble); messages.append(row);
    if (sentAt) { const time=document.createElement("time"); time.dateTime=sentAt; time.textContent=new Date(sentAt).toLocaleString(lang()); row.append(time); }
    messages.scrollTop=messages.scrollHeight;
  }
  function show(s) {
    current = s?.chatSessionId ?? null; mode = s?.supportMode ?? mode;
    messages.replaceChildren();
    if (s) s.messages.forEach(m => addMessage(m.messageContent, m.senderType === "AI" ? "generated" : null, m.sentAt));
    window.NafasAiSupportUi?.render(mode, current, !s);
    el("active-mode-indicator").hidden = !mode;
    const modeButton = [...document.querySelectorAll("[data-start-mode]")].find(b => b.dataset.startMode === mode);
    if (modeButton) el("active-mode-name").textContent = modeButton.textContent.trim();
    el("end-chat-button").hidden = !s || Boolean(s.endedAt);
    render();
  }
  async function load() {
    const r = await fetch("/Personal/ChatHistory", {cache:"no-store"});
    if (!r.ok || r.redirected) throw Error();
    sessions = await r.json(); list.replaceChildren();
    sessions.forEach(s => {
      const b = document.createElement("button"); b.type = "button"; b.className = "conversation-item";
      b.dataset.chatId=String(s.chatSessionId);
      b.dataset.i18nIgnore = ""; b.textContent = s.messages[0]?.messageContent?.slice(0,45) || "#" + s.chatSessionId;
      b.addEventListener("click", () => show(s)); list.append(b);
    });
  }
  el("ai-consent-agree").addEventListener("change", render);
  input.addEventListener("input", render);
  el("ai-consent-grant").addEventListener("click", async () => {
    if (!el("ai-consent-agree").checked || !version || consentBusy) return;
    consentBusy = true; render();
    try { await post("PersonalAiConsent", {agree:"true", version}); await consent(); }
    catch (_) { consentKnown = false; consentError = true; statusKey = ""; }
    finally { consentBusy = false; render(); }
  });
  el("ai-consent-withdraw").addEventListener("click", async () => {
    if (consentBusy) return;
    consentBusy = true; render();
    try { await post("WithdrawPersonalAiConsent"); await consent(); }
    catch (_) { consentKnown = false; consentError = true; statusKey = ""; }
    finally { consentBusy = false; render(); }
  });
  el("new-chat-button").addEventListener("click", () => { statusKey = ""; mode = null; show(null); });
  document.querySelectorAll("[data-start-mode]").forEach(b => b.addEventListener("click", () => {
    statusKey = ""; mode = b.dataset.startMode; show(null);
    el("active-mode-indicator").hidden = false;
    el("active-mode-name").textContent = b.textContent.trim();
  }));
  document.querySelectorAll(".suggestion-chip").forEach(b => b.addEventListener("click", () => {
    input.value = b.textContent.trim(); input.focus();
  }));
  el("end-chat-button").addEventListener("click", async () => {
    if (!current) return;
    try { await post("EndChat", {chatSessionId:String(current)}); await load(); show(sessions.find(s => s.chatSessionId === current)); }
    catch (_) { status("error"); }
  });
  cancel.addEventListener("click", async () => {
    if (!requestId) return;
    try { await post("CancelPersonalAi", {clientRequestId:requestId}); status("cancelled"); }
    catch (_) { status("error"); }
  });
  form.addEventListener("submit", async e => {
    e.preventDefault();
    const message = input.value.trim();
    if (!message || busy || !eligible || !consentKnown || !granted || !mode) return;
    busy = true; status("waiting");
    try {
      const safety = window.NafasSafety ? await window.NafasSafety.personal(message) : await (await post("PersonalAiSafety", {message, language:lang()})).json();
      if (safety.guidance) { addMessage(safety.guidance, "fallback"); status("fallback"); return; }
      if (!eligible) { status("expired"); return; }
      if (!granted) { status("missing"); return; }
      if (!current) {
        if (!mode) { status("mode"); return; }
        current = (await (await post("CreateChat", {mode})).json()).chatSessionId;
      }
      const fingerprint = JSON.stringify([current, message, lang()]);
      if (pendingFingerprint !== fingerprint) {
        pendingFingerprint = fingerprint; pendingKey = crypto.randomUUID();
      }
      requestId = pendingKey; render();
      const result = await (await post("GeneratePersonalAi", {
        chatSessionId:String(current), clientRequestId:requestId, message, language:lang()
      })).json();
      pendingKey = null; pendingFingerprint = null;
      if (result.generated && result.code === "Complete") {
        input.value = ""; await load(); show(sessions.find(s => s.chatSessionId === current)); status("saved");
      } else {
        if (result.code === "DuplicateConflict") {
          await load(); show(sessions.find(s => s.chatSessionId === current)); status("duplicate"); return;
        }
        if (result.code === "ConsentWithdrawn") {
          consentKnown = false;
          try { await consent(); } catch (_) { consentError = true; }
        }
        if (result.code === "SafetyBlocked" && result.text) addMessage(result.text, "fallback");
        status(({Timeout:"timeout", Truncated:"incomplete", InvalidResponse:"incomplete",
          ProviderUnavailable:"unavailable", UnexpectedModel:"unavailable", Busy:"modelBusy",
          Cancelled:"cancelled", SafetyBlocked:"fallback", NotEligible:"expired", EligibilityLost:"expired"})[result.code] ||
          (result.code === "ConsentWithdrawn" ? (consentKnown ? (granted ? "error" : "missing") : "consentError") : "error"));
      }
    } catch (_) { status("error"); }
    finally { busy = false; requestId = null; render(); }
  });
  ["voice-input-button","choose-image-button","take-photo-button","choose-pdf-button"]
    .forEach(id => { if (el(id)) el(id).disabled = true; });
  window.addEventListener("nafas:languagechange", render);
  render(); consent().catch(() => { consentKnown = false; consentError = true; render(); }); load().catch(() => status("error"));
});
