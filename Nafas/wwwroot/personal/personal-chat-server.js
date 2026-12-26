"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const el = id => document.getElementById(id);
  const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  const form = el("chat-form"), input = el("message-input"), list = el("conversation-list"), messages = el("chat-messages");
  if (!token || !form) return;
  const eligible = el("personal-server-token")?.dataset.aiEligible === "true";
  let current = null, sessions = [], mode = null, statusKey = "Choose a support mode first.";
  const tr = s => window.NafasPersonalI18n?.t(s) || s;
  async function post(action, fields = {}) {
    const response = await fetch("/Personal/" + action, { method:"POST", body:new URLSearchParams({...fields,__RequestVerificationToken:token}) });
    if (!response.ok || response.redirected) throw Error();
    return response;
  }
  function status(s) { statusKey=s; el("input-status").dataset.i18nIgnore=""; el("input-status").textContent = tr(s); }
  window.addEventListener("nafas:languagechange",()=>status(statusKey));
  function show(session) {
    current = session?.chatSessionId ?? null;
    if (session) mode = session.supportMode;
    const end=el("end-chat-button"); if(end) end.hidden=!session || Boolean(session.endedAt);
    input.disabled=!eligible || Boolean(session?.endedAt);
    messages.replaceChildren();
    window.NafasAiSupportUi?.render(mode, current, !session);
    if (!session) return;
    session.messages.forEach(m => {
      const row=document.createElement("div"); row.className="chat-message " + (m.senderType === "AI" ? "assistant" : "user"); row.dataset.i18nIgnore="";
      const label=document.createElement("span"); label.className="message-label"; label.dataset.aiLabel=m.senderType === "AI" ? "Nafas AI Support" : "You"; label.textContent=tr(label.dataset.aiLabel);
      const bubble=document.createElement("div"); bubble.className="message-bubble"; bubble.dir="auto"; bubble.textContent=m.messageContent;
      row.append(label,bubble);
      if(m.sentAt){const time=document.createElement("time");time.dateTime=m.sentAt;time.textContent=new Date(m.sentAt).toLocaleString(window.NafasPersonalI18n?.getLanguage() || "en");row.append(time);}
      messages.append(row);
    });
    messages.scrollTop=messages.scrollHeight;
  }
  async function load() {
    const response=await fetch("/Personal/ChatHistory",{cache:"no-store"});
    if(!response.ok || response.redirected) throw Error();
    sessions=await response.json(); list.replaceChildren();
    sessions.forEach(s => {
      const b=document.createElement("button"); b.type="button"; b.className="conversation-item";
      b.dataset.chatId=String(s.chatSessionId);
      b.textContent=s.messages[0]?.messageContent?.slice(0,45) || tr("New conversation"); b.dataset.i18nIgnore="";
      b.addEventListener("click",()=>show(s)); list.append(b);
    });
    window.NafasAiSupportUi?.sync();
  }
  el("new-chat-button")?.addEventListener("click",()=>{ current=null; mode=null; show(null); if(el("active-mode-indicator")) el("active-mode-indicator").hidden=true; if(eligible) status("Choose a support mode first."); });
  document.querySelectorAll("[data-start-mode]").forEach(b=>b.addEventListener("click",()=>{
    current=null; mode=b.dataset.startMode; show(null);
    if(el("active-mode-indicator")) el("active-mode-indicator").hidden=false;
    if(el("active-mode-name")) el("active-mode-name").textContent=b.textContent.trim();
    if (eligible) status("Ready to save a private message.");
  }));
  document.querySelectorAll(".suggestion-chip").forEach(b=>b.addEventListener("click",()=>{input.value=b.textContent.trim();input.focus();}));
  el("end-chat-button")?.addEventListener("click",async ()=>{
    if(current===null) return;
    try { await post("EndChat",{chatSessionId:String(current)}); await load(); show(sessions.find(s=>s.chatSessionId===current)); } catch (_) { status("Could not save or load your data. Please try again."); }
  });
  form.addEventListener("submit",async e=>{
    e.preventDefault(); const message=input.value.trim(); if(!message) return;
    try {
      if(current===null) { if(!mode) { status("Choose a support mode first."); return; } current=(await (await post("CreateChat",{mode})).json()).chatSessionId; }
      await post("SendChatMessage",{chatSessionId:String(current),message});
      input.value=""; await load(); show(sessions.find(s=>s.chatSessionId===current)); status("Message saved. AI replies are unavailable.");
    } catch (_) { status("Could not save or load your data. Please try again."); }
  });
  ["voice-input-button","choose-image-button","take-photo-button","choose-pdf-button"].forEach(id=>{
    const b=el(id); if(b){b.disabled=true;b.title=tr("Unavailable");}
  });
  if (!eligible) {
    input.disabled = true;
    el("send-button").disabled = true;
    el("new-chat-button").disabled = true;
    document.querySelectorAll("[data-start-mode], .suggestion-chip").forEach(b => b.disabled = true);
    status("A valid free trial or paid subscription is required to send messages. Your history remains available.");
  }
  window.NafasAiSupportUi?.sync();
  load().catch(()=>status("Could not save or load your data. Please try again."));
});
