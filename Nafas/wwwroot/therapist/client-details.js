"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const D = window.TherapistDemo, S = window.NafasTherapistState, clientId = new URLSearchParams(location.search).get("client");
  const client = D.getClient(clientId), content = document.getElementById("client-detail-content"), empty = document.getElementById("client-detail-empty");
  const active = S?.activeAccount(); let assignments = [], consultations = []; function refreshRelationships(){try{assignments=JSON.parse(localStorage.getItem("nafas.therapistAssignments.v1")||"[]");consultations=JSON.parse(localStorage.getItem("nafas.familyConsultations.v1")||"[]");}catch(_){assignments=[];consultations=[];}} refreshRelationships();
  const authorized = client && S?.canViewClientRecord(client, active?.email, assignments, S.readShared("bookings", []), consultations);
  let wellnessFrom = "", wellnessTo = "";
  if (!authorized) { content.hidden = true; empty.hidden = false; return; }
  content.hidden = false; empty.hidden = true;
  const relationshipCopy = document.getElementById("care-relationship-copy"), relationshipActions = document.getElementById("care-relationship-actions");
  function addButton(label, action, primary) { const button = D.element("button", primary ? "primary-button" : "secondary-button", label); button.type = "button"; button.dataset.careAction = action; relationshipActions.appendChild(button); }
  function render() {
    refreshRelationships();
    if (!S.canViewClientRecord(client, active?.email, assignments, S.readShared("bookings", []), consultations)) { content.hidden = true; empty.hidden = false; return; }
    content.hidden = false; empty.hidden = true;
    const assignedRelationship = (Array.isArray(assignments) ? assignments : []).some(row => row.personalEmail === (client.email || client.personalEmail) && row.therapistEmail === active?.email && row.status === "assigned");
    const assigned = client.status === "connected" && client.careStatus === "assigned" && (client.demo === true || assignedRelationship);
    document.getElementById("detail-client-name").textContent = client.name;
    document.getElementById("detail-client-reference").textContent = String(client.reference || client.email || client.familyEmail || client.id) + " - fictional";
    document.getElementById("detail-connection-status").textContent = client.connectionLabel;
    document.getElementById("detail-last-session").textContent = client.lastSession ? D.prettyDate(client.lastSession) : "No session available";
    const status = document.getElementById("detail-client-status"); status.className = "th-status " + client.status; status.textContent = client.status;
    document.getElementById("detail-authorized-content").hidden = !assigned;
    document.getElementById("detail-history-panel").hidden = !assigned;
    relationshipActions.replaceChildren();
    if (client.careStatus === "assigned" && client.status === "connected") {
      relationshipCopy.textContent = "Mutually confirmed fictional care relationship. This demo assignment is not connected to a real account.";
      const chat = D.element("a", "primary-button", "Open private demo chat"); chat.href = "/Therapist/TherapistChat?client=" + encodeURIComponent(client.id); relationshipActions.appendChild(chat);
      addButton("End demo care relationship", "end", false);
    } else if (client.careStatus === "requested") {
      relationshipCopy.textContent = "Ongoing care was requested in this sample. It is not assigned until the user separately confirms.";
      addButton("Simulate user's mutual acceptance", "accept", true);
    } else if (client.careStatus === "ended" || client.status === "former") {
      relationshipCopy.textContent = "This sample care relationship has ended. Authorized client information is hidden.";
    } else {
      const hasCompletedConsultation = D.sessions.some(session => session.clientId === client.id && session.status === "completed");
      relationshipCopy.textContent = hasCompletedConsultation ? "The consultation is complete. Requesting ongoing care is optional and does not assign a therapist." : "A consultation request or booking does not create an assigned therapist relationship.";
      if (hasCompletedConsultation) addButton("Request ongoing care relationship", "request", true);
    }
    const goals = document.getElementById("detail-goals"); goals.replaceChildren();
    if (client.goals.length) client.goals.forEach(goal => goals.appendChild(D.element("li", "", goal)));
    else goals.appendChild(D.element("li", "", "No goals have been authorized for this fictional profile."));
    document.getElementById("detail-followup").textContent = client.followup;
    const mood = document.getElementById("detail-mood-sharing"); mood.replaceChildren();
    const relationship = (Array.isArray(assignments) ? assignments : []).find(row => row.personalEmail === (client.email || client.personalEmail) && row.therapistEmail === active?.email && row.status === "assigned");
    const email = String(client.email || client.personalEmail || "").trim().toLowerCase();
    if (relationship && S.canViewWellness(relationship, active?.email)) { const range=document.createElement("div"),from=document.createElement("input"),to=document.createElement("input"),read=name=>{try{return JSON.parse(localStorage.getItem(`nafas.personal.v1:${email}:${name}`)||"null");}catch(_){return null;}}; from.type=to.type="date";from.setAttribute("aria-label","Wellness start date");to.setAttribute("aria-label","Wellness end date");from.value=wellnessFrom;to.value=wellnessTo;range.append(D.element("span","","Date range"),from,to);mood.append(range);const refresh=()=>{wellnessFrom=from.value;wellnessTo=to.value;render();};from.addEventListener("change",refresh);to.addEventListener("change",refresh);const wellness=S.wellnessSummary(relationship,active.email,read("moodHistory")||[],read("wellnessDays")||{},Date.now(),wellnessFrom||wellnessTo?{from:wellnessFrom||wellnessTo,to:wellnessTo||wellnessFrom}:null);if(wellness)mood.append(D.element("p","",`Self-reported mood check-ins (${wellness.rangeStart||"past 7 days"} to ${wellness.rangeEnd||"today"}): ${wellness.moodEntries}.`),D.element("p","",`Activity progress: ${wellness.activitiesCompleted}/${wellness.activitiesTotal} across ${wellness.activityDays} days.`),D.element("p","field-hint","This is not a diagnosis or proof of recovery."));else mood.append(D.element("p","","No wellness data is available for this date range.")); }
    else mood.append(D.element("p", "", "No current therapist-specific wellness permission is available. No wellness values are displayed."));
    const history = document.getElementById("detail-session-history"); history.replaceChildren();
    if (!client.history.length) history.appendChild(D.element("p", "empty-state compact-empty", "No authorized session history in this sample."));
    client.history.forEach(entry => { const row = D.element("div", "th-history-item"), copy = document.createElement("span"); copy.append(D.element("strong", "", entry.label + " - "), document.createTextNode(D.prettyDate(entry.date) + " — " + entry.summary)); row.append(copy, D.setStatus(entry.status)); history.appendChild(row); });
  }
  relationshipActions.addEventListener("click", event => {
    const button = event.target.closest("[data-care-action]"); if (!button) return;
    const action = button.dataset.careAction;
    if (action === "request") { client.careStatus = "requested"; relationshipCopy.textContent = "Ongoing care was requested in this sample. It is not assigned until the user separately confirms."; }
    else if (action === "accept") { client.careStatus = "assigned"; client.status = "connected"; client.connectionLabel = "Mutual care confirmation - fictional demo"; }
    else if (action === "end") { if (!window.confirm(window.TherapistI18n?.t("End this fictional care relationship?") || "End this fictional care relationship?")) return; client.careStatus = "ended"; client.status = "former"; client.connectionLabel = "Former client - fictional sample"; }
    D.persist(); render();
  });
  window.addEventListener("nafas:therapist-languagechange", render);
  window.addEventListener("storage", event => { if (event.key === "nafas.therapistAssignments.v1" || event.key?.startsWith("nafas.personal.v1:")) render(); });
  window.addEventListener("nafas:wellness-permission-change", render);
  render();
});
