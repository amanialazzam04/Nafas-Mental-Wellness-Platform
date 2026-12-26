(() => {
  const roots = [...document.querySelectorAll("[data-safety-context]")];
  if (!roots.length) return;
  const pending = new Map(); const inFlight = new Map();
  const lang = () => document.documentElement.lang === "ar" ||
    window.NafasPersonalI18n?.getLanguage?.() === "ar" || document.documentElement.dir === "rtl" ? "ar" : "en";
  const root = kind => roots.find(x => x.dataset.safetyContext === kind);
  const ack = kind => !!root(kind)?.querySelector("[data-safety-ack]")?.checked;
  async function post(action, fields) {
    const token = document.querySelector("[data-safety-token] input[name=__RequestVerificationToken]")?.value;
    if (!token) throw Error("MissingToken");
    const body = new URLSearchParams({__RequestVerificationToken:token, ...fields});
    const r = await fetch("/SafetyWorkflow/" + action, {method:"POST", credentials:"same-origin", body});
    if (!r.ok) throw Error("SafetyRequestFailed");
    return r.json();
  }
  async function execute(kind, action, fields, key) {
    const acknowledged = ack(kind);
    const base = {...fields, language:lang(), acknowledged:String(acknowledged)};
    let token = pending.get(key);
    let result = await post(action, {...base, ...(token ? {eventToken:token} : {})});
    if (result.eventToken) {
      token = result.eventToken; pending.set(key, token);
      result = await post(action, {...base, eventToken:token});
    }
    pending.delete(key);
    return result;
  }
  function check(kind, action, fields, key) { if (inFlight.has(key)) return inFlight.get(key); const task = execute(kind, action, fields, key).finally(() => inFlight.delete(key)); inFlight.set(key, task); return task; }
  const personal = text => check("personal","CheckPersonal",{message:text},"p:"+text);
  const journal = id => check("journal","CheckJournal",{journalEntryId:String(id)},"j:"+id);
  const family = text => check("family","CheckFamily",{message:text},"f:"+text);
  window.NafasSafety = {personal,journal,family};
  let journalId = null;
  window.addEventListener("nafas:journal-reflection", e => { journalId = e.detail.entryId; });
  for (const r of roots) {
    const output = r.querySelector("[data-safety-result]");
    const show = result => {
      const note = result.persisted ? (lang()==="ar" ? " حُفظ التنبيه الداخلي." : " Internal alert saved.") :
        result.code ? (lang()==="ar" ? " تعذر حفظ التنبيه." : " The alert could not be saved.") : "";
      output.textContent = (result.guidance || (lang()==="ar" ? "لا توجد إشارة صريحة مطابقة." : "No explicit matching signal.")) + note;
    };
    const fail = () => { output.textContent = lang()==="ar" ? "تعذر إكمال الطلب. إذا كان هناك خطر فوري، اتصل بالطوارئ المحلية أو تواصل مع شخص موثوق قريب." : "The request could not be completed. If there is immediate danger, contact local emergency services or a trusted person nearby."; };
    r.querySelector("[data-safety-form]")?.addEventListener("submit", async e => {
      e.preventDefault();
      try {
        const text = new FormData(e.currentTarget).get("safetyText");
        show(await (r.dataset.safetyContext === "personal" ? personal(text) : family(text)));
      } catch (_) { fail(); }
    });
    r.querySelector("[data-safety-journal]")?.addEventListener("click", async () => {
      if (journalId === null) return;
      try { show(await journal(journalId)); } catch (_) { fail(); }
    });
  }
})();
