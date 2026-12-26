"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const D = window.TherapistDemo, S = window.NafasTherapistState;
  const email = String(D?.activeTherapistEmail || "").toLowerCase();
  const list = document.getElementById("chat-conversation-list"), messages = document.getElementById("chat-messages");
  const search = document.getElementById("chat-search"), form = document.getElementById("chat-composer");
  const input = document.getElementById("chat-message"), name = document.getElementById("chat-client-name");
  const status = document.getElementById("chat-client-status"), unread = document.getElementById("chat-unread-count");
  if (!D || !S) return;
  let selected = "";
  function safeRows(key) { try { const value = JSON.parse(localStorage.getItem(key) || "[]"); return Array.isArray(value) ? value : []; } catch (_) { return []; } }
  function authorized() {
    const assignments = safeRows("nafas.therapistAssignments.v1"), people = new Map();
    assignments.filter(row => row.therapistEmail === email && row.status === "assigned").forEach(row => people.set("personal:" + row.personalEmail, { key: "personal:" + row.personalEmail, email: row.personalEmail, name: row.personalName || row.personalEmail, relationship: "Assigned therapist", type: "personal" }));
    S.readShared("bookings", []).filter(row => row.therapistEmail === email && ["approved-awaiting-payment", "confirmed", "completed"].includes(row.status)).forEach(row => people.set("personal:" + row.personalEmail, { key: "personal:" + row.personalEmail, email: row.personalEmail, name: row.personalName || row.personalEmail, relationship: "Accepted consultation", type: "personal" }));
    const consultations = safeRows("nafas.familyConsultations.v1");
    consultations.filter(row => S.canMessageFamily(email, row.familyEmail, row.id, consultations)).forEach(row => {
      const key = "family:" + row.id;
      people.set(key, { key, email: row.familyEmail, name: row.familyName || "Family User", relationship: "Confirmed Family consultation", type: "family", consultationId: row.id });
    });
    return [...people.values()];
  }
  function allMessages() { const rows = S.readShared("messages", []); return Array.isArray(rows) ? rows : []; }
  function matches(row, person) { return row.therapistEmail === email && (person.type === "family" ? row.familyEmail === person.email && row.consultationId === person.consultationId : row.personalEmail === person.email && !row.familyEmail); }
  function convo(person) { return allMessages().filter(row => matches(row, person)).sort((a, b) => String(a.at).localeCompare(String(b.at))); }
  function markRead(person) { S.writeShared("messages", allMessages().map(row => matches(row, person) && ["personal-user", "family-user"].includes(row.from) ? { ...row, read: true } : row)); }
  function renderList() {
    const query = search.value.trim().toLowerCase(); list.replaceChildren();
    const people = authorized().filter(person => person.name.toLowerCase().includes(query) || person.email.toLowerCase().includes(query));
    if (!people.length) { list.append(D.element("p", "empty-state compact-empty", "No eligible conversations. Family messages require a confirmed paid consultation.")); return; }
    people.forEach(person => {
      const thread = convo(person), button = D.element("button", "th-chat-person"); button.type = "button"; button.dataset.chatClient = person.key;
      button.setAttribute("aria-current", String(selected === person.key));
      const copy = D.element("span", "th-chat-person-copy"); copy.append(D.element("strong", "", person.name), D.element("small", "", thread.at(-1)?.text || person.relationship)); button.append(copy);
      if (thread.some(row => ["personal-user", "family-user"].includes(row.from) && !row.read)) button.append(D.element("span", "th-unread-dot", ""));
      list.append(button);
    });
  }
  function renderThread() {
    messages.replaceChildren(); const person = authorized().find(row => row.key === selected);
    if (!person) { name.textContent = "No conversation selected"; status.textContent = "Choose an eligible professional relationship."; unread.textContent = "0 unread messages"; form.hidden = true; return; }
    form.hidden = false; name.textContent = person.name;
    status.textContent = person.relationship + " · demo messaging only. Not an emergency service; responses are not immediate.";
    const thread = convo(person), count = thread.filter(row => ["personal-user", "family-user"].includes(row.from) && !row.read).length;
    unread.textContent = count + " unread demo message(s)";
    thread.forEach(row => { const bubble = D.element("article", "th-chat-bubble" + (row.from === "therapist" ? " therapist" : "")); bubble.append(D.element("p", "", row.text), D.element("time", "", new Date(row.at).toLocaleString(window.TherapistI18n?.lang() === "ar" ? "ar-JO" : "en"))); messages.append(bubble); });
    if (!thread.length) messages.append(D.element("p", "empty-state compact-empty", "No messages yet."));
    messages.scrollTop = messages.scrollHeight; markRead(person);
  }
  list.addEventListener("click", event => { const button = event.target.closest("[data-chat-client]"); if (!button || !authorized().some(row => row.key === button.dataset.chatClient)) return; selected = button.dataset.chatClient; renderList(); renderThread(); });
  search.addEventListener("input", renderList);
  form.addEventListener("submit", event => {
    event.preventDefault(); const person = authorized().find(row => row.key === selected), text = input.value.trim(); if (!person || !text || text.length > 2000) return;
    if (person.type === "family" && !S.canMessageFamily(email, person.email, person.consultationId, safeRows("nafas.familyConsultations.v1"))) { renderList(); renderThread(); return; }
    const rows = allMessages(); rows.push({ id: "msg-" + Date.now().toString(36), therapistEmail: email, ...(person.type === "family" ? { familyEmail: person.email, consultationId: person.consultationId } : { personalEmail: person.email }), conversationId: person.key, from: "therapist", text, at: new Date().toISOString(), read: false, demo: true });
    if (!S.writeShared("messages", rows)) return; input.value = ""; renderList(); renderThread();
  });
  window.addEventListener("storage", event => { if ([S.sharedKeys.messages, S.sharedKeys.bookings, "nafas.therapistAssignments.v1", "nafas.familyConsultations.v1"].includes(event.key)) { renderList(); renderThread(); } });
  window.addEventListener("nafas:therapist-languagechange", () => { renderList(); renderThread(); });
  renderList(); renderThread();
});
