"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const el = id => document.getElementById(id);
  const input = el("message-input"), send = el("send-button"), messages = el("chat-messages");
  const defaultAvatar = el("assistant-avatar").firstElementChild.cloneNode(true);
  const modes = {
    emotional: {name:"Emotional Support", description:"Share a thought, a feeling, or something you would like to explore.", starters:["I've had a difficult day","I feel overwhelmed","I just need someone to listen"]},
    educational: {name:"Psychoeducation", description:"Explore general mental wellness information at your own pace.", starters:["What is stress?","How can sleep affect mood?","What is a grounding exercise?"]},
    routine: {name:"Routine Coach", description:"Plan a small, manageable step for your day.", starters:["Help me plan one small task","How can I build a bedtime routine?","Help me organize my morning"]}
  };
  const tr = text => window.NafasPersonalI18n?.t(text) || text;
  let mode = null, session = null, pending = null, confirmed = false;
  const dialog = el("ai-mode-confirm");
  const toggle = document.querySelector(".ai-panel-toggle"), panel = el("ai-sidebar-content");
  messages.tabIndex = -1;
  const mobile = matchMedia("(max-width: 760px)");
  let expanded = !mobile.matches;
  function panelState() {
    panel.hidden = mobile.matches && !expanded;
    toggle.setAttribute("aria-expanded", String(!panel.hidden));
  }
  toggle.addEventListener("click", () => { expanded = !expanded; panelState(); });
  function closeMobilePanel() {
    if (!mobile.matches) return;
    expanded = false; panelState();
    requestAnimationFrame(() => messages.focus({preventScroll:true}));
  }
  el("conversation-list").addEventListener("click", e => { if (e.target.closest(".conversation-item")) closeMobilePanel(); });
  el("new-chat-button").addEventListener("click", closeMobilePanel);
  mobile.addEventListener("change", () => { expanded = !mobile.matches; panelState(); });
  panelState();
  function sync() {
    send.disabled = input.disabled || !input.value.trim() || send.dataset.aiBlocked === "true";
    el("ai-history-empty").hidden = Boolean(el("conversation-list").children.length);
    document.querySelectorAll("[data-start-mode]").forEach(b => b.setAttribute("aria-pressed", String(b.dataset.startMode === mode)));
    document.querySelectorAll("[data-chat-id]").forEach(b => b.setAttribute("aria-current", String(session !== null && b.dataset.chatId === String(session))));
  }
  function welcome() {
    const box = document.createElement("div");
    box.className = "ai-welcome"; box.id = "welcome-message"; box.dataset.i18nIgnore = ""; box.dataset.mode = mode || "";
    const icon = document.createElement("span"); icon.className = "ai-welcome-icon"; icon.setAttribute("aria-hidden","true");
    const source = document.querySelector('[data-start-mode="' + (mode || "emotional") + '"] .ai-icon svg');
    if (source) icon.append(source.cloneNode(true));
    const h = document.createElement("h3"); h.id = "welcome-title"; h.textContent = tr(modes[mode]?.name || "Start a conversation");
    const p = document.createElement("p"); p.id = "welcome-description"; p.textContent = tr(modes[mode]?.description || "Choose a support mode to see relevant starting points.");
    box.append(icon,h,p);
    if (modes[mode]) {
      const label = document.createElement("span"); label.className = "ai-starter-label"; label.textContent = tr("Example prompts");
      const list = document.createElement("div"); list.className = "ai-starters"; list.id = "suggestion-list";
      modes[mode].starters.forEach(text => {
        const b = document.createElement("button"); b.type = "button"; b.textContent = tr(text);
        b.addEventListener("click", () => { input.value = b.textContent; input.dispatchEvent(new Event("input", {bubbles:true})); input.focus(); });
        list.append(b);
      });
      box.append(label,list);
    }
    messages.replaceChildren(box);
  }
  function render(nextMode, nextSession, empty) {
    mode = nextMode || null; session = nextSession ?? null;
    const selected = document.querySelector('[data-start-mode="' + (mode || "") + '"] .ai-icon svg');
    const avatar = el("assistant-avatar"); avatar.dataset.mode = mode || "";
    avatar.replaceChildren((selected || defaultAvatar).cloneNode(true));
    el("assistant-description").textContent = tr(modes[mode]?.name || "Private text history");
    if (empty) welcome();
    sync();
  }
  document.querySelectorAll("[data-start-mode]").forEach(b => b.addEventListener("click", e => {
    if (confirmed) return;
    if (session !== null && mode === b.dataset.startMode) { e.preventDefault(); e.stopImmediatePropagation(); return; }
    if (session !== null && mode && mode !== b.dataset.startMode) {
      e.preventDefault(); e.stopImmediatePropagation(); pending = b; dialog.showModal();
    } else if (mobile.matches) closeMobilePanel();
  }, true));
  dialog.querySelector("[data-ai-cancel]").addEventListener("click", () => dialog.close());
  dialog.querySelector("[data-ai-confirm]").addEventListener("click", () => {
    const next = pending; dialog.close(); if (!next) return;
    confirmed = true; try { next.click(); } finally { confirmed = false; pending = null; }
    closeMobilePanel();
  });
  dialog.addEventListener("close", () => { if (!confirmed) pending = null; });
  input.addEventListener("input", sync);
  window.addEventListener("nafas:languagechange", () => {
    el("assistant-description").textContent = tr(modes[mode]?.name || "Private text history");
    if (el("welcome-message")) welcome();
    document.querySelectorAll("[data-ai-label]").forEach(n => { n.textContent = tr(n.dataset.aiLabel); });
  });
  new MutationObserver(sync).observe(el("conversation-list"), {childList:true});
  window.NafasAiSupportUi = {render, sync};
  render(null, null, true);
});
