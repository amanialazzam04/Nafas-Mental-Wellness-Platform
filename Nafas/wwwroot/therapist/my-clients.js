"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const D = window.TherapistDemo, S = window.NafasTherapistState;
  const search = document.getElementById("client-search"), filter = document.getElementById("client-status-filter"), list = document.getElementById("client-list");
  if (!D || !S || !search || !filter || !list) return;
  function category(client) {
    if (client.status === "former" || client.careStatus === "ended") return "previous";
    if (String(client.id).startsWith("family-consultation-") || client.careStatus === "consultation-only") return "family";
    if (client.status === "connected" && client.careStatus === "assigned") return "assigned";
    return "session";
  }
  function render() {
    let assignments=[]; try { assignments=JSON.parse(localStorage.getItem("nafas.therapistAssignments.v1")||"[]"); } catch (_) {}
    const query = search.value.trim().toLowerCase(), selected = filter.value;
    const matches = D.clients.filter(client => {
      const reference = String(client.reference || client.email || client.personalEmail || client.id || "");
      return (selected === "all" || category(client) === selected) && (String(client.name || "").toLowerCase().includes(query) || reference.toLowerCase().includes(query));
    });
    list.replaceChildren();
    if (!matches.length) { const empty = D.element("div", "empty-state compact-empty"); empty.append(D.element("span", "empty-state-icon", "○"), D.element("h3", "", "No client records match"), D.element("p", "", "Try another name, reference, or relationship category.")); list.append(empty); return; }
    matches.forEach(client => {
      const card = D.element("article", "th-client-card"), top = D.element("div", "th-card-topline"), identity = D.element("div"), meta = D.element("div", "th-client-meta"), actions = D.element("div", "th-card-actions"), detail = D.element("a", "primary-button", "Open Client Details →"), kind = category(client), reference = String(client.reference || client.email || client.personalEmail || client.id || "SAMPLE");
      identity.append(D.element("h2", "", client.name || "Client record"), D.element("p", "", reference + (client.demo ? " · fictional sample" : "")));
      top.append(identity, D.setStatus(client.status));
      const email=String(client.email||client.personalEmail||"").trim().toLowerCase(), relationship=(Array.isArray(assignments)?assignments:[]).find(row=>String(row?.personalEmail||"").trim().toLowerCase()===email&&String(row?.therapistEmail||"").trim().toLowerCase()===String(S.activeAccount()?.email||"").toLowerCase()&&row.status==="assigned"), wellnessState=relationship&&S.canViewWellness(relationship,S.activeAccount()?.email)?"Wellness sharing authorized":"No wellness permission";
      meta.append(D.element("span", "", client.connectionLabel || kind), D.element("span", "", "Last session: " + (client.lastSession ? D.prettyDate(client.lastSession) : "No session available")), D.element("span", "", wellnessState));
      detail.href = "/Therapist/ClientDetails?client=" + encodeURIComponent(client.id); actions.append(detail); card.append(top, meta, actions); list.append(card);
    });
  }
  search.addEventListener("input", render); filter.addEventListener("change", render);
  window.addEventListener("nafas:therapist-languagechange", render); window.addEventListener("nafas:wellness-permission-change", render); window.addEventListener("storage", event => { if (["nafas.therapistAssignments.v1", "nafas.therapistBookings.v1", "nafas.familyConsultations.v1"].includes(event.key)) render(); });
  render();
});
