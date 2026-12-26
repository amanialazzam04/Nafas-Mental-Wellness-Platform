"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const el = id => document.getElementById("fg-ai-" + id);
  if (!el("form")) return;
  const token = el("token").querySelector("input").value;
  const words = {
    title:["Local AI Family Guidance","الإرشاد العائلي بالذكاء الاصطناعي المحلي"],
    notice:["Use general questions only. No names or private records. This service does not diagnose, prescribe, monitor or contact anyone.","استخدم أسئلة عامة فقط دون أسماء أو سجلات خاصة. لا تشخّص الخدمة أو تصف العلاج أو تراقب أو تتصل بأحد."],
    agree:["I agree to local processing","أوافق على المعالجة المحلية"],
    grant:["Grant consent","منح الموافقة"], withdraw:["Withdraw consent","سحب الموافقة"],
    clear:["Clear this tab's history","مسح سجل علامة التبويب"], question:["General question","سؤال عام"],
    send:["Request guidance","اطلب الإرشاد"], cancel:["Cancel request","إلغاء الطلب"],
    safety:["Safety & Crisis Guidance","إرشادات السلامة والأزمات"],
    waiting:["Waiting for the local model…","بانتظار النموذج المحلي…"],
    generated:["Local AI response","رد النموذج المحلي"], fallback:["Predefined safety guidance","إرشاد سلامة محدد مسبقًا"],
    you:["You","أنت"], ready:["Consent granted.","تم منح الموافقة."], missing:["Consent required.","تلزم الموافقة."],
    failed:["The response is unavailable. Please try again later.","الرد غير متاح. حاول لاحقًا."],
    cancelled:["Request cancelled.","أُلغي الطلب."], cleared:["Tab history cleared.","مُسح سجل علامة التبويب."]
  };
  const language = () => window.NafasFamilyI18n?.getLanguage() === "ar" ? "ar" : "en";
  const t = k => words[k]?.[language() === "ar" ? 1 : 0] || "";
  let granted=false, version=null, owner=null, consentText=null, history=[], active=null, status="missing";
  const key = () => owner ? "nafas.family.ai.tab.v1:" + owner : null;
  function save() {
    if (!key()) return;
    try { sessionStorage.setItem(key(), JSON.stringify(history.slice(-40))); } catch (_) {}
  }
  function clear() {
    if (key()) try { sessionStorage.removeItem(key()); } catch (_) {}
    history=[];
  }
  function render() {
    document.querySelectorAll("[data-fai]").forEach(n => n.textContent=t(n.dataset.fai));
    el("consent-text").textContent=consentText?.[language()] || "";
    el("status").textContent=t(status);
    el("grant").disabled=granted || !version || !el("agree").checked || !!active;
    el("withdraw").disabled=!granted;
    el("send").disabled=!granted || !!active || !el("input").value.trim();
    el("cancel").hidden=!active;
    el("history").replaceChildren();
    history.forEach(row => {
      const box=document.createElement("div"), label=document.createElement("small"), p=document.createElement("p");
      box.className="fg-message" + (row.kind==="you" ? " user" : "");
      label.textContent=t(row.kind); p.textContent=row.text; p.dir="auto"; box.append(label,p); el("history").append(box);
    });
  }
  async function post(action, fields, signal) {
    const r=await fetch("/Family/"+action,{method:"POST",cache:"no-store",credentials:"same-origin",
      body:new URLSearchParams({...fields,__RequestVerificationToken:token}),signal});
    if (!r.ok || r.redirected) throw Error();
    return r;
  }
  async function consent() {
    const r=await fetch("/Family/FamilyAiConsentStatus",{cache:"no-store",credentials:"same-origin"});
    if (!r.ok || r.redirected) throw Error();
    const data=await r.json(), id=String(data.userId);
    if (!/^\d+$/.test(id)) throw Error();
    if (owner !== id) {
      owner=id; history=[];
      try { const rows=JSON.parse(sessionStorage.getItem(key()) || "[]");
        if (Array.isArray(rows)) history=rows.filter(x => x && ["you","generated","fallback"].includes(x.kind) && typeof x.text==="string").slice(-40);
      } catch (_) {}
    }
    granted=data.granted; version=data.version; consentText={ar:data.textAr,en:data.textEn};
    if (!granted) clear();
    el("agree").checked=false; status=granted ? "ready" : "missing"; render();
  }
  async function cancel() {
    if (!active) return;
    const req=active; active=null; req.controller.abort();
    try { await post("CancelFamilyAi",{clientRequestId:req.id}); } catch (_) {}
    status="cancelled"; render();
  }
  el("agree").addEventListener("change",render);
  el("input").addEventListener("input",render);
  el("grant").addEventListener("click",async () => {
    if (!el("agree").checked || !version) return;
    try { await post("FamilyAiConsent",{agree:"true",version}); await consent(); }
    catch (_) { status="failed"; render(); }
  });
  el("withdraw").addEventListener("click",async () => {
    if (active) await cancel();
    try { await post("WithdrawFamilyAiConsent",{}); clear(); await consent(); }
    catch (_) { status="failed"; render(); }
  });
  el("clear").addEventListener("click",() => { clear(); status="cleared"; render(); });
  el("cancel").addEventListener("click",cancel);
  el("form").addEventListener("submit",async e => {
    e.preventDefault(); const question=el("input").value.trim();
    if (!granted || active || !question) return;
    const req={id:crypto.randomUUID(),controller:new AbortController()}; active=req; status="waiting"; render();
    try {
      const safety = window.NafasSafety ? await window.NafasSafety.family(question) : null;
      if (safety?.guidance) { history.push({kind:"fallback",text:safety.guidance}); save(); status="ready"; return; }
      const response=await (await post("GenerateFamilyAi",{clientRequestId:req.id,message:question,language:language()},req.controller.signal)).json();
      if (active !== req) return;
      if (["Complete","SafetyBlocked"].includes(response.code) && typeof response.text==="string") {
        history.push({kind:"you",text:question},{kind:response.code==="Complete" ? "generated" : "fallback",text:response.text});
        save(); el("input").value=""; status="ready";
      } else status="failed";
    } catch (_) { if (active === req) status="failed"; }
    finally { if (active === req) { active=null; render(); } }
  });
  window.addEventListener("nafas:language-change",render);
  render(); consent().catch(() => { status="failed"; render(); });
});
