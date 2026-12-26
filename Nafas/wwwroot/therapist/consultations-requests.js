"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const D = window.TherapistDemo;
  const list = document.getElementById("request-list");
  const familyList = document.getElementById("family-request-list");
  const personalList = document.getElementById("personal-request-list");
  const assignmentList = document.getElementById("assignment-request-list");
  const feedback = document.createElement("p");
  feedback.className = "form-feedback";
  feedback.setAttribute("role", "status");
  feedback.setAttribute("aria-live", "polite");
  list.after(feedback);
  let active = "all";
  const title = status => status === "pending" ? "Pending" : status === "awaiting-user-confirmation" ? "Awaiting User Confirmation" : status === "reschedule-requested" ? "Reschedule Requested" : status === "scheduled" ? "Confirmed" : status === "declined" ? "Declined" : status;
  function render() {
    const items = D.requests.filter(request => active === "all" || (active === "pending" && request.status === "pending") || (active === "responded" && request.status !== "pending"));
    list.replaceChildren();
    if (!items.length) { list.appendChild(D.element("div", "empty-state compact-empty", "No consultation requests match this filter.")); return; }
    items.forEach(request => {
      const card = D.element("article", "th-request-card");
      const top = D.element("div", "th-card-topline"), copy = D.element("div");
      copy.append(D.element("h2", "", D.clientName(request.clientId)), D.element("p", "", "Fictional request - preferred " + D.prettyDate(request.date)));
      top.append(copy, D.setStatus(title(request.status)));
      card.append(top, D.element("p", "th-card-copy", request.topic), D.element("p", "th-card-copy", request.message));
      if (request.introductory) card.appendChild(D.element("p", "th-card-copy", "First consultation - proposed demo policy · 15 minutes · Free. Eligibility is not automatically renewed when choosing a different therapist."));
      if (request.proposal) card.appendChild(D.element("p", "th-proposal-feedback", "Proposed time preview: " + D.prettyDate(request.proposal.date) + " at " + request.proposal.time + ". Not sent to a user."));
      const actions = D.element("div", "th-card-actions");
      if (request.status === "pending") {
        [["accept", "Preview accept", "primary-button"], ["decline", "Preview decline", "secondary-button"]].forEach(([action, label, style]) => {
          const button = D.element("button", style, label); button.type = "button"; button.dataset.requestAction = action; button.dataset.requestId = request.id; actions.appendChild(button);
        });
        const propose = D.element("button", "secondary-button", "Propose another time"); propose.type = "button"; propose.dataset.requestProposal = request.id; actions.appendChild(propose);
      }
      if (["awaiting-user-confirmation", "reschedule-requested"].includes(request.status)) {
        const confirm = D.element("button", "primary-button", "Simulate user confirmation"); confirm.type = "button"; confirm.dataset.userConfirm = request.id; actions.appendChild(confirm);
        const cancel = D.element("button", "secondary-button", "Cancel demo request"); cancel.type = "button"; cancel.dataset.cancelRequest = request.id; actions.appendChild(cancel);
      }
      if (request.status === "scheduled") {
        const link = D.element("a", "secondary-button", "Open Sessions"); link.href = "/Therapist/Sessions"; actions.appendChild(link);
      }
      if (actions.childElementCount) card.appendChild(actions);
      if (request.proposing && request.status === "pending") {
        const form = D.element("form", "th-proposal-form"), dateLabel = D.element("label", "", "Suggested date"), date = D.element("input"), timeLabel = D.element("label", "", "Suggested time"), time = D.element("input"), submit = D.element("button", "primary-button", "Preview proposal");
        form.dataset.requestProposalForm = request.id; date.type = "date"; date.name = "date"; date.required = true; date.min = D.dayOffset(0); date.value = request.date;
        time.type = "time"; time.name = "time"; time.required = true; time.value = "10:00"; submit.type = "submit";
        dateLabel.append(date); timeLabel.append(time); form.append(dateLabel, timeLabel, submit); card.appendChild(form);
      }
      list.appendChild(card);
    });
  }
  function renderFamilyRequests() {
    if (!familyList) return;
    let all = []; try { all = JSON.parse(localStorage.getItem("nafas.familyConsultations.v1") || "[]"); } catch (_) {}
    if (!Array.isArray(all)) all = [];
    const own = all.filter(item => item?.kind === "family-consultation" && item.therapistEmail === D.activeTherapistEmail);
    syncFamilySessions(own);
    familyList.replaceChildren();
    if (!own.length) { familyList.append(D.element("p", "empty-state", "No Family consultation requests for this therapist.")); return; }
    own.slice().reverse().forEach(request => {
      const card = D.element("article", "th-request-card");
      card.append(D.element("h3", "", request.familyName || "Family account"), D.element("p", "", `${request.topic} · ${request.format} · ${request.date} ${request.time}`), D.element("p", "", `${Number(request.priceJod).toFixed(2)} ${request.currency || "JOD"} · ${request.status}`));
      const actions = D.element("div", "th-card-actions");
      if (request.status === "pending-therapist-approval") [["approved-awaiting-payment", "Approve request"], ["declined", "Decline"]].forEach(([status, label]) => { const button = D.element("button", status === "declined" ? "secondary-button" : "primary-button", label); button.type = "button"; button.addEventListener("click", () => updateFamilyRequest(request.id, item => { item.status = status; item.paymentStatus = status === "declined" ? "not-payable" : "awaiting-family-payment"; item.updatedAt = new Date().toISOString(); })); actions.append(button); });
      if (request.status === "confirmed") { const done = D.element("button", "secondary-button", "Mark completed"); done.type = "button"; done.addEventListener("click", () => updateFamilyRequest(request.id, item => { item.status = "completed"; item.completedAt = new Date().toISOString(); })); const cancel = D.element("button", "secondary-button", "Cancel consultation · full demo refund"); cancel.type = "button"; cancel.addEventListener("click", () => updateFamilyRequest(request.id, item => { item.status = "refund-requested"; item.refundPercent = item.refundPolicy?.therapistCancellation ?? 100; item.cancellationInitiator = "therapist"; item.cancellationRequestedAt = new Date().toISOString(); item.updatedAt = new Date().toISOString(); })); actions.append(done, cancel); }
      if (request.status === "pending-therapist-approval") { const propose = D.element("button", "secondary-button", "Propose another time"); propose.type = "button"; propose.addEventListener("click", () => { const date = prompt("Suggested date (YYYY-MM-DD)", request.date), time = prompt("Suggested time (HH:MM)", request.time); if (!date || !time || !/^\d{4}-\d{2}-\d{2}$/.test(date) || !/^\d{2}:\d{2}$/.test(time)) return; updateFamilyRequest(request.id, item => { item.proposal = { date, time }; item.status = "reschedule-proposed"; item.updatedAt = new Date().toISOString(); }); }); actions.append(propose); }
      if (actions.childElementCount) card.append(actions); familyList.append(card);
    });
  }
  function readPersonalRequests() { let rows = []; try { rows = JSON.parse(localStorage.getItem("nafas.therapistBookings.v1") || "[]"); } catch (_) {} return (Array.isArray(rows) ? rows : []).filter(row => row && row.kind === "individual" && row.therapistEmail === D.activeTherapistEmail); }
  function hasBookingConflict(request, date, time) {
    const state = window.NafasTherapistState, personal = readPersonalRequests(), family = (() => { try { const rows = JSON.parse(localStorage.getItem("nafas.familyConsultations.v1") || "[]"); return (Array.isArray(rows) ? rows : []).filter(row => row?.therapistEmail === D.activeTherapistEmail); } catch (_) { return []; } })(), groups = state?.readShared("groups", []) || [];
    const records = [...personal, ...family, ...groups.filter(row => row?.therapistEmail === D.activeTherapistEmail), ...D.sessions];
    return state?.hasCrossPortalSchedulingConflict(records, { date, time, durationMinutes: Number(request.durationMinutes || request.therapistSnapshot?.durationMinutes) || 50 }, [request.id, request.sourceId, `shared-family-${request.id}`, `shared-personal-${request.id}`]) ?? true;
  }
  function updatePersonalRequest(id, action, payload) {
    const rows = readPersonalRequests(), request = rows.find(row => row.id === id); if (!request) return;
    if (["accept", "propose"].includes(action)) { let accounts = {}; try { accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) {} const settings = accounts[D.activeTherapistEmail]?.therapistProfile || {}, date = action === "propose" ? payload?.date : request.date, time = action === "propose" ? payload?.time : request.time; if (!window.NafasTherapistState.isWithinAvailability(settings, date, time)) { feedback.textContent = "This proposed appointment is outside your working hours or on an unavailable date."; return; } }
    if ((action === "accept" || action === "propose") && hasBookingConflict(request, action === "propose" ? payload?.date : request.date, action === "propose" ? payload?.time : request.time)) { feedback.textContent = "This time conflicts with another confirmed or pending appointment. Propose another time or decline."; return; }
    let updated = action === "propose" ? window.NafasTherapistState.transitionBooking(request, action, Date.now(), payload) : window.NafasTherapistState.transitionBooking(request, action);
    if (!updated) { feedback.textContent = "This request cannot make that transition. Check its current status and proposed time."; return; }
    if (action === "propose") Object.assign(updated, { proposedDate: payload.date, proposedTime: payload.time });
    if (action === "decline") updated.declineReason = payload || "";
    const all = (() => { try { const value = JSON.parse(localStorage.getItem("nafas.therapistBookings.v1") || "[]"); return Array.isArray(value) ? value : []; } catch (_) { return []; } })();
    const next = all.map(row => row.id === id && row.therapistEmail === D.activeTherapistEmail ? updated : row);
    try { localStorage.setItem("nafas.therapistBookings.v1", JSON.stringify(next));
      const personalKey = `nafas.personal.v1:${request.personalEmail}:individualBookings`, bookings = JSON.parse(localStorage.getItem(personalKey) || "[]"), personalRows = Array.isArray(bookings) ? bookings : [];
      const index = personalRows.findIndex(row => String(row.id) === String(request.sourceId)); if (index >= 0) { const { id: _sharedId, sourceId: _sourceId, personalEmail: _personalEmail, personalName: _personalName, therapistEmail: _therapistEmail, kind: _kind, ...local } = updated; personalRows[index] = local; localStorage.setItem(personalKey, JSON.stringify(personalRows)); }
      const noticeKey = `nafas.personal.v1:${request.personalEmail}:notifications`, existing = JSON.parse(localStorage.getItem(noticeKey) || "[]"), notifications = Array.isArray(existing) ? existing : [];
      notifications.push({ id: `therapist-${Date.now().toString(36)}`, type: "therapist-booking-update", message: action === "accept" ? "Your therapist accepted the request. Complete the demo payment to confirm." : action === "decline" ? "Your therapist declined the request." : "Your therapist proposed another time for your request.", createdAt: new Date().toISOString(), read: false }); localStorage.setItem(noticeKey, JSON.stringify(notifications.slice(-100)));
    } catch (_) { feedback.textContent = "Could not synchronize this demo decision."; return; }
    renderPersonalRequests();
  }
  function renderPersonalRequests() {
    if (!personalList) return; const rows = readPersonalRequests(); personalList.replaceChildren();
    syncPersonalSessions(rows);
    if (!rows.length) { personalList.append(D.element("p", "empty-state", "No individual requests for this therapist.")); return; }
    rows.slice().reverse().forEach(request => {
      const card = D.element("article", "th-request-card"); card.append(D.element("h3", "", request.personalName || "Personal User"), D.element("p", "", `${request.therapistSnapshot?.name || request.therapist} · ${request.date} ${request.time} · ${request.type}`), D.element("p", "", `Status: ${request.status}`));
      if (request.note) card.append(D.element("p", "th-card-copy", `Request note: ${request.note}`));
      if (request.status === "pending-therapist-approval") {
        const actions = D.element("div", "th-card-actions"), accept = D.element("button", "primary-button", "Accept · Await payment"), decline = D.element("button", "secondary-button", "Decline with reason"), propose = D.element("button", "secondary-button", "Propose another time");
        accept.type = decline.type = propose.type = "button"; accept.addEventListener("click", () => { if (request.kind !== "consultation") { let accounts = {}; try { accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) {} const amount = Number.parseFloat(String(request.samplePrice || "").replace(/[^0-9.]/g, "")); if (!window.NafasTherapistState.canAcceptPaidBooking(accounts[D.activeTherapistEmail]?.therapistIndividualPriceApproval, { ...request, priceJod: amount })) { feedback.textContent = "An Admin-approved individual price matching this request is required before acceptance."; return; } } updatePersonalRequest(request.id, "accept"); }); decline.addEventListener("click", () => { const reason = prompt("Reason for declining (optional)") || ""; updatePersonalRequest(request.id, "decline", reason); });
        propose.addEventListener("click", () => { const date = prompt("Alternative date (YYYY-MM-DD)", request.date), time = prompt("Alternative time (HH:MM)", request.time); if (date && time) updatePersonalRequest(request.id, "propose", { date, time }); }); actions.append(accept, decline, propose); card.append(actions);
      } else if (request.status === "confirmed") { const done = D.element("button", "secondary-button", "Mark session completed"); done.type = "button"; done.addEventListener("click", () => { updatePersonalRequest(request.id, "complete"); const tx = window.NafasTherapistState.readShared("transactions", []), all = Array.isArray(tx) ? tx : [], amount = Number.parseFloat(String(request.samplePrice || "").replace(/[^0-9.]/g, "")), transaction = all.find(item => item.id === `booking-${request.id}`), completedAt = new Date().toISOString(); if (transaction) { transaction.status = "completed"; transaction.completedAt = completedAt; } else if (amount > 0) { const rate = window.NafasTherapistState.readShared("commission", null)?.percent, configured = rate !== null && rate !== undefined && Number.isFinite(Number(rate)) && Number(rate) >= 0 && Number(rate) <= 100; all.push({ id: `booking-${request.id}`, bookingId: request.id, therapistEmail: D.activeTherapistEmail, personalEmail: request.personalEmail, amountJod: amount, commissionPercent: configured ? Number(rate) : null, commissionSnapshotConfigured: configured, status: "completed", completedAt, demo: true }); } window.NafasTherapistState.writeShared("transactions", all); }); card.append(done); }
      if (request.status === "approved-awaiting-payment") card.append(D.element("p", "field-hint", "Accepted. Waiting for the Personal User's simulated payment; no session is confirmed yet."));
      personalList.append(card);
    });
  }
  function renderAssignments() {
    if (!assignmentList) return; let all = []; try { all = JSON.parse(localStorage.getItem("nafas.therapistAssignments.v1") || "[]"); } catch (_) {} if (!Array.isArray(all)) all = [];
    const own = all.filter(item => item?.therapistEmail === D.activeTherapistEmail); assignmentList.replaceChildren();
    if (!own.length) { assignmentList.append(D.element("p", "empty-state", "No assigned therapist requests for this account.")); return; }
    own.slice().reverse().forEach(record => { const card = D.element("article", "th-request-card"); card.append(D.element("h3", "", record.personalName || "Personal User"), D.element("p", "", `Relationship request · ${record.status}`)); const actions = D.element("div", "th-card-actions");
      if (record.status === "pending-therapist-approval") { [["accept", "Accept relationship request"], ["decline", "Decline relationship request"]].forEach(([action, label]) => { const button = D.element("button", action === "accept" ? "primary-button" : "secondary-button", label); button.type = "button"; button.addEventListener("click", () => { const latest = (() => { try { return JSON.parse(localStorage.getItem("nafas.therapistAssignments.v1") || "[]"); } catch (_) { return []; } })(), current = latest.find(item => item.id === record.id); if (!current) return; const changed = window.NafasTherapistState.transitionAssignment(current, action); if (!changed) return; localStorage.setItem("nafas.therapistAssignments.v1", JSON.stringify(latest.map(item => item.id === record.id ? changed : item))); const key = `nafas.personal.v1:${record.personalEmail}:notifications`, notices = (() => { try { const v = JSON.parse(localStorage.getItem(key) || "[]"); return Array.isArray(v) ? v : []; } catch (_) { return []; } })(); notices.push({ id: `assignment-${Date.now().toString(36)}`, type: "assigned-therapist", message: action === "accept" ? "The therapist accepted your assignment request. Review and accept it in Profile." : "The therapist declined your assignment request.", createdAt: new Date().toISOString(), read: false }); localStorage.setItem(key, JSON.stringify(notices.slice(-100))); renderAssignments(); }); actions.append(button); }); }
      if (record.status === "awaiting-user-acceptance") card.append(D.element("p", "field-hint", "Accepted by therapist; waiting for the Personal User to confirm."));
      if (record.status === "assigned") { const end = D.element("button", "secondary-button", "End relationship"); end.type = "button"; end.addEventListener("click", () => { if (!confirm("End this demo relationship?")) return; const latest = JSON.parse(localStorage.getItem("nafas.therapistAssignments.v1") || "[]"); localStorage.setItem("nafas.therapistAssignments.v1", JSON.stringify(latest.map(item => item.id === record.id ? { ...item, status: "ended", endedAt: new Date().toISOString() } : item))); renderAssignments(); }); actions.append(end); }
      if (actions.childElementCount) card.append(actions); assignmentList.append(card); });
  }
  function syncPersonalSessions(rows) {
    let changed = false;
    rows.forEach(request => {
      if (!["confirmed", "completed", "cancelled", "refund-requested", "refunded"].includes(request.status)) return;
      const clientId = request.personalEmail ? "personal-user-"+encodeURIComponent(request.personalEmail) : `personal-booking-${request.id}`;
      if (!D.clients.some(client => client.id === clientId)) { D.clients.push({ id: clientId, name: String(request.personalName || "Personal User").slice(0, 80), email: request.personalEmail, status: request.status === "confirmed" ? "scheduled" : request.status, careStatus: "session-only", connectionLabel: "Individual booking only · no assigned therapist relationship", goals: [], followup: "No ongoing care relationship is implied.", moodShared: false, moodSummary: "Wellness sharing is not authorized by booking.", history: [] }); changed = true; }
      const sessionId = `session-for-${request.id}`, status = request.status === "confirmed" ? "scheduled" : request.status === "completed" ? "completed" : "cancelled";
      let session = D.sessions.find(item => item.id === sessionId);
      if (!session) { session = { id: sessionId, clientId, date: request.proposedDate || request.date, time: request.proposedTime || request.time, label: "Individual session", status, format: request.type || "Online", duration: Number(request.therapistSnapshot?.durationMinutes) || 50, priceJod: Number.parseFloat(String(request.samplePrice || "").replace(/[^0-9.]/g, "")) || 0, consultationRequestId: request.id, clinicAddress: request.therapistSnapshot?.clinicAddress || null }; D.sessions.push(session); changed = true; }
      else if (session.status !== status) { session.status = status; changed = true; }
    });
    if (changed) D.persist();
  }
  function syncFamilySessions(requests) {
    let changed = false;
    requests.forEach(request => {
      const clientId = `family-consultation-${request.id}`;
      if (!["confirmed", "completed", "cancelled", "refund-requested", "refunded"].includes(request.status)) return;
      if (!D.clients.some(client => client.id === clientId)) { D.clients.push({ id: clientId, name: "Family consultation", familyEmail: request.familyEmail, status: request.status === "confirmed" ? "scheduled" : request.status, careStatus: "consultation-only", connectionLabel: "Family consultation only · no Personal User records", goals: [], followup: "No ongoing care relationship is implied.", moodShared: false, moodSummary: "No wellness data is authorized.", history: [] }); changed = true; }
      const sessionId = `session-for-${request.id}`, sessionStatus = request.status === "confirmed" ? "scheduled" : request.status === "completed" ? "completed" : "cancelled";
      let session = D.sessions.find(item => item.id === sessionId);
      if (!session) { session = { id: sessionId, clientId, date: request.date, time: request.time, label: "Family consultation", status: sessionStatus, format: request.format, duration: 50, priceJod: request.priceJod, consultationRequestId: request.id }; D.sessions.push(session); changed = true; }
      else if (session.status !== sessionStatus || session.date !== request.date || session.time !== request.time) { Object.assign(session, { status: sessionStatus, date: request.date, time: request.time }); changed = true; }
    });
    if (changed) D.persist();
  }
  function updateFamilyRequest(id, change) { let all = []; try { all = JSON.parse(localStorage.getItem("nafas.familyConsultations.v1") || "[]"); } catch (_) {} if (!Array.isArray(all)) return; let blocked = false; all = all.map(item => { if (item?.id !== id || item.therapistEmail !== D.activeTherapistEmail) return item; const next = { ...item }; change(next); const state = window.NafasTherapistState, checkingProposal = next.status === "reschedule-proposed", mustValidate = next.status === "approved-awaiting-payment" || checkingProposal; if (next.status === "approved-awaiting-payment") { let accounts = {}; try { accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) {} const provider = accounts[D.activeTherapistEmail], approval = provider?.therapistConsultationPriceApproval; if (approval?.status !== "approved" || Math.round(Number(approval.amountJod) * 100) !== Math.round(Number(item.priceJod) * 100)) { blocked = true; return item; } } if (mustValidate) { let accounts = {}; try { accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) {} const provider = accounts[D.activeTherapistEmail], date = checkingProposal ? next.proposal?.date : next.date, time = checkingProposal ? next.proposal?.time : next.time, slot = state?.validateAppointmentSlot([...readPersonalRequests(), ...all, ...(state.readShared("groups", []) || []), ...D.sessions], { date, time, durationMinutes: Number(next.durationMinutes) || 50 }, provider?.therapistProfile || {}, [id, `shared-family-${id}`]); if (!slot?.ok) { blocked = true; return item; } } return next; }); if (blocked) { feedback.textContent = "This appointment is unavailable, overlaps another session, or lacks an approved price."; return; } try { localStorage.setItem("nafas.familyConsultations.v1", JSON.stringify(all)); } catch (_) {} renderFamilyRequests(); }
  document.querySelectorAll("[data-request-filter]").forEach(button => button.addEventListener("click", () => {
    active = button.dataset.requestFilter;
    document.querySelectorAll("[data-request-filter]").forEach(item => { const selected = item === button; item.classList.toggle("active", selected); item.setAttribute("aria-pressed", String(selected)); });
    render();
  }));
  list.addEventListener("click", event => {
    const action = event.target.closest("[data-request-action]"), proposal = event.target.closest("[data-request-proposal]"), confirm = event.target.closest("[data-user-confirm]"), cancel = event.target.closest("[data-cancel-request]");
    if (action) {
      const request = D.requests.find(item => item.id === action.dataset.requestId);
      if (request) { request.status = action.dataset.requestAction === "accept" ? "awaiting-user-confirmation" : "declined"; if (request.status === "awaiting-user-confirmation") request.proposal = request.proposal || { date: request.date, time: "10:00" }; D.persist(); }
      feedback.textContent = action.dataset.requestAction === "accept" ? "Demo response prepared. The user must confirm before a consultation is scheduled." : "Demo request marked declined. No message was sent."; render(); return;
    }
    if (proposal) { const request = D.requests.find(item => item.id === proposal.dataset.requestProposal); if (request) request.proposing = !request.proposing; render(); return; }
    if (cancel) { const request = D.requests.find(item => item.id === cancel.dataset.cancelRequest); if (request) request.status = "cancelled"; D.persist(); feedback.textContent = "Demo consultation request cancelled. No real user or calendar was changed."; render(); return; }
    if (confirm) {
      const request = D.requests.find(item => item.id === confirm.dataset.userConfirm); if (!request) return;
      const date = request.proposal?.date || request.date, time = request.proposal?.time || "10:00", id = "session-for-" + request.id;
      if (date < D.dayOffset(0)) { feedback.textContent = "A consultation cannot be scheduled for a past date."; return; }
      if (D.hasOverlap(date, time, id, request.duration || 15)) { feedback.textContent = "This time overlaps another confirmed sample session. Propose another time."; return; }
      const existing = D.sessions.find(item => item.id === id);
      const session = { id, clientId: request.clientId, date, time, label: request.introductory ? "15-minute introductory consultation" : "Consultation", status: "scheduled", format: "Demo - not a real booking", duration: request.duration || 15, priceJod: request.introductory ? 0 : request.priceJod || 0, consultationRequestId: request.id };
      if (existing) Object.assign(existing, session); else D.sessions.push(session);
      request.status = "scheduled";
      const client = D.getClient(request.clientId); if (client) client.status = "scheduled";
      D.persist(); feedback.textContent = "Demo consultation marked confirmed after the simulated user confirmation. No appointment was sent or created outside this page."; render(); return;
    }
  });
  list.addEventListener("submit", event => {
    const form = event.target.closest("[data-request-proposal-form]"); if (!form) return;
    event.preventDefault(); if (!form.reportValidity()) return;
    const request = D.requests.find(item => item.id === form.dataset.requestProposalForm), date = form.elements.date.value;
    if (date < D.dayOffset(0)) { feedback.textContent = "Choose today or a future date."; return; }
    if (request) { request.proposal = { date, time: form.elements.time.value }; request.proposing = false; request.status = "reschedule-requested"; D.persist(); feedback.textContent = "Alternative time preview prepared. It has not been sent; user confirmation is still required."; }
    render();
  });
  window.addEventListener("nafas:therapist-languagechange", render);
  window.addEventListener("storage", event => { if (event.key === "nafas.familyConsultations.v1") renderFamilyRequests(); });
  window.addEventListener("storage", event => { if (event.key === "nafas.therapistBookings.v1") renderPersonalRequests(); });
  window.addEventListener("storage", event => { if (event.key === "nafas.therapistAssignments.v1") renderAssignments(); });
  render(); renderFamilyRequests(); renderPersonalRequests(); renderAssignments();
});
