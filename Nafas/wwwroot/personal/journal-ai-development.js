"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const el = id => document.getElementById(id);
  const dialog = el("reflection-dialog"), token = document.querySelector("#personal-server-token input")?.value;
  if (!dialog || !token || !el("journal-ai-controls")) return;
  const words = {
    agree:["I agree to this processing","أوافق على هذه المعالجة"],
    grant:["Grant consent","منح الموافقة"], decline:["Decline consent","رفض الموافقة"],
    withdraw:["Withdraw consent","سحب الموافقة"], generate:["Generate AI Reflection","إنشاء تأمل بالذكاء الاصطناعي"],
    cancel:["Cancel request","إلغاء الطلب"], missing:["Journal AI consent is required.","يلزم منح موافقة مستقلة لتأمل اليومية."],
    declined:["Consent declined. Your journal remains available.","رُفضت الموافقة. تبقى اليومية متاحة."],
    withdrawn:["Consent withdrawn. Your journal remains available.","سُحبت الموافقة. تبقى اليومية متاحة."],
    subscription:["An eligible trial or subscription is required for AI reflection.","يلزم اشتراك أو تجربة مؤهلة لتأمل الذكاء الاصطناعي."],
    generating:["Generating a temporary reflection…","يجري إنشاء تأمل مؤقت…"],
    cancelled:["Request cancelled.","أُلغي الطلب."],
    unavailable:["The local model is unavailable.","النموذج المحلي غير متاح."],
    timeout:["The request timed out.","انتهت مهلة الطلب."],
    failed:["Reflection is unavailable. Your journal is unchanged.","التأمل غير متاح. لم تتغير يوميتك."],
    tooLong:["This entry exceeds the reflection context limit. Your journal is unchanged.","تتجاوز التدوينة حد سياق التأمل. لم تتغير يوميتك."],
    temporary:["Temporary AI reflection · Not saved","تأمل مؤقت بالذكاء الاصطناعي · غير محفوظ"],
    guidance:["Predefined safety guidance","إرشاد سلامة محدد مسبقًا"],
    ready:["Choose Generate to request a reflection.","اختر إنشاء التأمل لطلبه."],
    error:["Could not complete the request. Please try again.","تعذر إكمال الطلب. حاول مجددًا."]
  };
  const language = () => window.NafasPersonalI18n?.getLanguage() === "en" ? "en" : "ar";
  const t = key => words[key]?.[language() === "en" ? 0 : 1] || "";
  let entry = null, version = null, texts = null, granted = false, eligible = false;
  let status = "", result = null, active = null, key = null, epoch = 0, blocked = false, declined = false;
  async function post(action, fields = {}, signal) {
    const r = await fetch("/Personal/" + action, {method:"POST",cache:"no-store",credentials:"same-origin",
      body:new URLSearchParams({...fields,__RequestVerificationToken:token}), signal});
    if (!r.ok || r.redirected) throw Error();
    return r;
  }
  function render() {
    [["journal-ai-agree-label","agree"],["journal-ai-grant","grant"],["journal-ai-decline","decline"],
     ["journal-ai-withdraw","withdraw"],["journal-ai-generate","generate"],["journal-ai-cancel","cancel"]]
      .forEach(([id,k]) => el(id).textContent = t(k));
    el("journal-ai-description").textContent = texts?.[language()] || "";
    el("journal-ai-status").textContent = status ? t(status) : "";
    el("journal-ai-agree").disabled = granted || !eligible || !!active || !version;
    el("journal-ai-grant").disabled = granted || !eligible || !!active || !version || !el("journal-ai-agree").checked;
    el("journal-ai-decline").hidden = granted;
    el("journal-ai-withdraw").hidden = !granted;
    el("journal-ai-generate").disabled = !granted || !eligible || !!active || blocked;
    el("journal-ai-cancel").hidden = !active;
    const response = el("reflection-response");
    response.hidden = !result;
    response.textContent = result ? t(result.kind) + "\n" + result.text : "";
  }
  function setStatus(value) { status = value; render(); }
  async function consent() {
    const r = await fetch("/Personal/JournalAiConsentStatus",{cache:"no-store",credentials:"same-origin"});
    if (!r.ok || r.redirected) throw Error();
    const data = await r.json();
    granted = data.granted; eligible = data.eligible; version = data.version;
    texts = {ar:data.textAr,en:data.textEn}; el("journal-ai-agree").checked = false;
    if (!blocked) status = declined ? "declined" : !eligible ? "subscription" : granted ? "ready" : "missing";
    render();
  }
  async function cancel() {
    if (!active) return;
    const request = active; active = null; request.controller.abort();
    try { await post("CancelJournalReflection",{clientRequestId:request.id}); } catch (_) {}
    if (entry !== null) setStatus("cancelled");
  }
  function clear() {
    epoch++; entry = null; key = null; result = null; blocked = false; declined = false;
    texts = null; version = null; granted = false; eligible = false; status = "";
    if (active) void cancel();
    render();
  }
  window.addEventListener("nafas:journal-reflection", async event => {
    clear(); const current = ++epoch; entry = event.detail.entryId;
    dialog.showModal(); render();
    try {
      // The independent route is checked before consent or subscription.
      const safety = window.NafasSafety ? await window.NafasSafety.journal(entry) : await (await post("JournalAiSafety",{journalEntryId:entry,language:language()})).json();
      if (current !== epoch) return;
      if (safety.guidance) { blocked = true; result = {kind:"guidance",text:safety.guidance}; }
      await consent();
    } catch (_) { if (current === epoch) setStatus("error"); }
  });
  el("journal-ai-agree").addEventListener("change", render);
  el("journal-ai-grant").addEventListener("click", async () => {
    if (!el("journal-ai-agree").checked || !version) return;
    try { await post("JournalAiConsent",{agree:"true",version}); declined = false; await consent(); }
    catch (_) { setStatus("error"); }
  });
  el("journal-ai-decline").addEventListener("click", async () => {
    try { await post("WithdrawJournalAiConsent"); declined = true; result = null; await consent(); }
    catch (_) { setStatus("error"); }
  });
  el("journal-ai-withdraw").addEventListener("click", async () => {
    if (active) await cancel();
    try { await post("WithdrawJournalAiConsent"); declined = false; result = null; await consent(); setStatus("withdrawn"); }
    catch (_) { setStatus("error"); }
  });
  el("journal-ai-generate").addEventListener("click", async () => {
    if (entry === null || active || !granted || !eligible || blocked) return;
    key ||= crypto.randomUUID();
    const request = {id:key,controller:new AbortController()}, current = epoch;
    active = request; result = null; setStatus("generating");
    try {
      const data = await (await post("GenerateJournalReflection",
        {journalEntryId:entry,clientRequestId:request.id,language:language()},request.controller.signal)).json();
      if (current !== epoch || active !== request) return;
      key = null;
      if (data.generated && data.code === "Complete") {
        result = {kind:"temporary",text:data.text}; status = "";
      } else if (data.code === "SafetyBlocked" && data.text) {
        result = {kind:"guidance",text:data.text}; status = "";
      } else {
        status = ({Timeout:"timeout",ProviderUnavailable:"unavailable",ConsentRequired:"missing",
          ConsentWithdrawn:"missing",NotEligible:"subscription",EligibilityLost:"subscription",
          InvalidInput:"tooLong",Cancelled:"cancelled"})[data.code] || "failed";
      }
    } catch (_) { if (current === epoch && active === request) status = "error"; }
    finally { if (active === request) { active = null; render(); } }
  });
  el("journal-ai-cancel").addEventListener("click", () => void cancel());
  dialog.addEventListener("close", clear);
  window.addEventListener("pagehide", clear);
  window.addEventListener("nafas:languagechange", render);
});
