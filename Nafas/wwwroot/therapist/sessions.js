"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const D = window.TherapistDemo, list = document.getElementById("session-list");
  const S = window.NafasTherapistState, therapistEmail = String(S?.activeAccount()?.email || D?.activeTherapistEmail || "").toLowerCase();
  const calendar = document.getElementById("session-calendar");
  let active = "all", viewMode = "list", scheduleDate = D.dayOffset(0), calendarMonth = new Date(new Date().getFullYear(), new Date().getMonth(), 1);
  const dateInput = document.getElementById("session-current-date");
  if (dateInput) dateInput.value = scheduleDate;
  function sharedScheduleRecords() {
    const read = key => { try { const value = JSON.parse(localStorage.getItem(key) || "[]"); return Array.isArray(value) ? value : []; } catch (_) { return []; } };
    const personal = read("nafas.therapistBookings.v1").filter(row => String(row.therapistEmail || "").toLowerCase() === therapistEmail);
    const family = read("nafas.familyConsultations.v1").filter(row => String(row.therapistEmail || "").toLowerCase() === therapistEmail);
    const groups = (S?.readShared("groups", []) || []).filter(row => String(row.therapistEmail || "").toLowerCase() === therapistEmail);
    return [...personal, ...family, ...groups, ...D.sessions];
  }
  function therapistScheduleSettings() {
    try { const accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); return accounts[therapistEmail]?.therapistProfile || S?.read("settings", {}) || {}; } catch (_) { return S?.read("settings", {}) || {}; }
  }
  function syncSharedSessions() {
    const existingBookings = (() => { try { return JSON.parse(localStorage.getItem("nafas.therapistBookings.v1") || "[]"); } catch (_) { return []; } })();
    const existingFamily = (() => { try { return JSON.parse(localStorage.getItem("nafas.familyConsultations.v1") || "[]"); } catch (_) { return []; } })();
    const sourceIds = new Set([...(Array.isArray(existingBookings) ? existingBookings : []), ...(Array.isArray(existingFamily) ? existingFamily : [])].map(row => row?.id));
    D.sessions.splice(0, D.sessions.length, ...D.sessions.filter(session => !session.sharedSource && !sourceIds.has(session.consultationRequestId)));
    const addClient = (id, name, personalEmail, familyEmail) => { let client = D.clients.find(row => row.id === id); if (!client) { client = { id, name: String(name || "Client account"), email: personalEmail || "", familyEmail: familyEmail || "", status: "connected", careStatus: familyEmail ? "consultation-only" : "session-only", connectionLabel: familyEmail ? "Family consultation" : "Individual booking", goals: [], followup: "No ongoing care relationship is implied.", history: [] }; D.clients.push(client); } return client; };
    const status = value => ({ confirmed: "scheduled", completed: "completed", cancelled: "cancelled", "refund-requested": "cancelled", refunded: "cancelled", "no-show": "no-show" })[value] || null;
    const personal = (() => { try { const rows = JSON.parse(localStorage.getItem("nafas.therapistBookings.v1") || "[]"); return Array.isArray(rows) ? rows : []; } catch (_) { return []; } })();
    personal.filter(row => String(row.therapistEmail || "").toLowerCase() === therapistEmail && status(row.status)).forEach(row => { const clientId = "personal-user-" + encodeURIComponent(String(row.personalEmail || "")); addClient(clientId, row.personalName, row.personalEmail); D.sessions.push({ id: "shared-personal-" + row.id, sharedSource: "personal", clientId, date: row.proposedDate || row.date, time: row.proposedTime || row.time, label: "Individual session", status: row.rescheduleStatus === "pending-user-confirmation" ? "reschedule-requested" : status(row.status), proposal: row.rescheduleProposal || row.proposal || null, format: row.type || "Online", duration: Number(row.therapistSnapshot?.durationMinutes) || 50, priceJod: Number(row.priceSnapshotJod ?? row.therapistSnapshot?.price) || 0, consultationRequestId: row.id, clinicAddress: row.therapistSnapshot?.clinicAddress || "", sourceId: row.sourceId }); });
    const family = (() => { try { const rows = JSON.parse(localStorage.getItem("nafas.familyConsultations.v1") || "[]"); return Array.isArray(rows) ? rows : []; } catch (_) { return []; } })();
    family.filter(row => String(row.therapistEmail || "").toLowerCase() === therapistEmail && status(row.status)).forEach(row => { const clientId = "family-consultation-" + row.id; addClient(clientId, row.familyName || "Family consultation", "", row.familyEmail); D.sessions.push({ id: "shared-family-" + row.id, sharedSource: "family", clientId, date: row.date, time: row.time, label: "Family consultation", status: row.rescheduleStatus === "pending-user-confirmation" ? "reschedule-requested" : status(row.status), proposal: row.rescheduleProposal || row.proposal || null, format: row.format || "Online", duration: Number(row.durationMinutes) || 50, priceJod: Number(row.priceJod) || 0, consultationRequestId: row.id, clinicAddress: row.clinicAddress || "" }); });
    (S?.readShared("groups", []) || []).filter(row => String(row.therapistEmail || "").toLowerCase() === therapistEmail && ["published", "completed"].includes(row.status)).forEach(row => { D.sessions.push({ id: "shared-group-" + row.id, sharedSource: "group", readOnly: true, clientId: "", date: String(row.startsAt || "").slice(0, 10), time: String(row.startsAt || "").slice(11, 16), label: row.title || "Group support session", status: row.status === "completed" ? "completed" : "scheduled", format: "Group audio-only simulation", duration: Number(row.durationMinutes) || 60, priceJod: Number(row.approvedPriceJod ?? row.priceSnapshotJod ?? row.priceJod) || 0, consultationRequestId: row.id }); });
  }
  function persistRescheduleProposal(session, date, time) {
    if (!S || !session.consultationRequestId) return true;
    const proposal = { date, time }, timestamp = Date.now();
    if (session.sharedSource === "personal" || String(session.consultationRequestId).includes(":")) {
      const rows = S.readShared("bookings", []), request = rows.find(row => row.id === session.consultationRequestId && String(row.therapistEmail || "").toLowerCase() === therapistEmail), updated = request && S.updateReschedule(request, "propose", proposal, timestamp); if (!updated) return false;
      const next = rows.map(row => row.id === request.id ? updated : row); if (!S.writeShared("bookings", next)) return false;
      try { const key = `nafas.personal.v1:${request.personalEmail}:individualBookings`, envelope = JSON.parse(localStorage.getItem(key) || "null"), values = envelope?.version === 1 ? envelope.data : [], local = values.map(row => String(row.id) === String(request.sourceId) ? { ...row, rescheduleProposal: proposal, rescheduleStatus: "pending-user-confirmation" } : row); localStorage.setItem(key, JSON.stringify({ version: 1, data: local })); } catch (_) { return false; }
      return true;
    }
    const rows = (() => { try { const value = JSON.parse(localStorage.getItem("nafas.familyConsultations.v1") || "[]"); return Array.isArray(value) ? value : []; } catch (_) { return []; } })(), request = rows.find(row => row.id === session.consultationRequestId && String(row.therapistEmail || "").toLowerCase() === therapistEmail), updated = request && S.updateReschedule(request, "propose", proposal, timestamp); if (!updated) return false;
    try { localStorage.setItem("nafas.familyConsultations.v1", JSON.stringify(rows.map(row => row.id === request.id ? updated : row))); return true; } catch (_) { return false; }
  }
  function statusLabel(status) {
    return ({ scheduled: "Confirmed", confirmed: "Confirmed", "awaiting-payment": "Awaiting Payment", "reschedule-requested": "Reschedule Requested", cancelled: "Cancelled", completed: "Completed", "no-show": "No-show" })[status] || status;
  }
  function markRefund(transactionId, percent, reason) { const S=window.NafasTherapistState,rows=S?.readShared("transactions",[]),transaction=(Array.isArray(rows)?rows:[]).find(row=>row.id===transactionId);if(!transaction||!(Number(percent)>0))return;transaction.status=reason==="exceptional"?"refund-exception-review":"refund-requested";transaction.refundPercent=reason==="exceptional"?null:Number(percent);transaction.refundReason=reason||"therapist cancellation";S.writeShared("transactions",rows); }
  function syncPortalSession(session, action, reason="") { const S=window.NafasTherapistState,id=session.consultationRequestId;if(!S||!id)return;if(String(id).includes(":")){const rows=S.readShared("bookings",[]),request=rows.find(row=>row.id===id);if(!request)return;const done=action==="complete",missed=action==="no-show",updated={...request,status:done?"completed":missed?"no-show":request.paymentStatus==="simulated-succeeded"?"refund-requested":"cancelled",...(done?{completedAt:new Date().toISOString()}:missed?{noShowAt:new Date().toISOString(),refundPercent:0}:{cancellationInitiator:"therapist",cancellationReason:reason,refundPercent:100,paymentStatus:request.paymentStatus==="simulated-succeeded"?"refund-pending-admin":request.paymentStatus,cancelledAt:new Date().toISOString()})};S.writeShared("bookings",rows.map(row=>row.id===id?updated:row));if(missed&&request.paymentStatus==="simulated-succeeded"){const tx=S.readShared("transactions",[]),transaction=tx.find(row=>row.id===`booking-${id}`);if(transaction){transaction.status="completed";transaction.completedAt=updated.noShowAt;transaction.noShowAt=updated.noShowAt;S.writeShared("transactions",tx);}}if(!done&&!missed&&request.paymentStatus==="simulated-succeeded")markRefund(`booking-${id}`,100,reason||"therapist cancellation");if(done){const amount=Number.parseFloat(String(request.samplePrice||"").replace(/[^0-9.]/g,"")),tx=S.readShared("transactions",[]),transaction=tx.find(row=>row.id===`booking-${id}`);if(transaction){transaction.status="completed";transaction.completedAt=updated.completedAt;S.writeShared("transactions",tx);}else if(amount>0){const rate=S.readShared("commission",null)?.percent,configured=rate!==null&&rate!==undefined&&Number.isFinite(Number(rate))&&Number(rate)>=0&&Number(rate)<=100;S.writeShared("transactions",[...tx,{id:`booking-${id}`,bookingId:id,therapistEmail:D.activeTherapistEmail,personalEmail:request.personalEmail,amountJod:amount,commissionPercent:configured?Number(rate):null,commissionSnapshotConfigured:configured,status:"completed",completedAt:updated.completedAt,demo:true}]);}}try{const key=`nafas.personal.v1:${request.personalEmail}:individualBookings`,state=JSON.parse(localStorage.getItem(key)||"null"),bookings=state?.version===1?state.data:[];localStorage.setItem(key,JSON.stringify({version:1,data:bookings.map(row=>String(row.id)===String(request.sourceId)?{...row,status:updated.status,refundPercent:updated.refundPercent}:row)}));}catch(_){}return;}const rows=(()=>{try{return JSON.parse(localStorage.getItem("nafas.familyConsultations.v1")||"[]");}catch(_){return[];}})(),request=rows.find(row=>row.id===id&&row.therapistEmail===D.activeTherapistEmail);if(!request)return;request.status=action==="complete"?"completed":action==="no-show"?"no-show":"refund-requested";request.completedAt=action==="complete"?new Date().toISOString():request.completedAt;if(action==="no-show"){request.noShowAt=new Date().toISOString();request.refundPercent=0;}else if(action!=="complete"){request.cancellationInitiator="therapist";request.cancellationReason=reason;request.refundPercent=100;request.cancellationRequestedAt=new Date().toISOString();}localStorage.setItem("nafas.familyConsultations.v1",JSON.stringify(rows));if(action==="no-show"&&request.paymentStatus==="simulated-succeeded"){const tx=S.readShared("transactions",[]),transaction=tx.find(row=>row.id===`family-${id}`);if(transaction){transaction.status="completed";transaction.completedAt=request.noShowAt;transaction.noShowAt=request.noShowAt;S.writeShared("transactions",tx);}}if(action!=="complete"&&action!=="no-show"&&request.paymentStatus==="simulated-succeeded")markRefund(`family-${id}`,100,reason||"therapist cancellation");if(action==="complete"&&Number(request.priceJod)>0){const tx=S.readShared("transactions",[]);const transaction=tx.find(row=>row.id===`family-${id}`);if(transaction){transaction.status="completed";transaction.completedAt=request.completedAt;}else tx.push({id:`family-${id}`,bookingId:id,therapistEmail:D.activeTherapistEmail,familyEmail:request.familyEmail,source:"family-consultation",amountJod:Number(request.priceJod),commissionPercent:request.commissionPercent,commissionSnapshotConfigured:request.commissionPercent!==null&&request.commissionPercent!==undefined&&request.commissionPercent!==""&&Number.isFinite(Number(request.commissionPercent))&&Number(request.commissionPercent)>=0&&Number(request.commissionPercent)<=100,status:"completed",paidAt:request.paidAt,completedAt:request.completedAt,demo:true});S.writeShared("transactions",tx);} }
  function card(session) {
    const box = D.element("article", "th-session-card"), time = D.element("div", "th-session-time"), details = D.element("div"), top = D.element("div", "th-card-topline"), copy = D.element("div");
    time.append(D.element("strong", "", D.prettyDate(session.date)), D.element("span", "", session.time));
    copy.append(D.element("h2", "", D.clientName(session.clientId)), D.element("p", "", session.label + " - " + session.format));
    top.append(copy, D.setStatus(statusLabel(session.status))); details.appendChild(top);
    if (session.priceJod === 0 && session.duration === 15) details.appendChild(D.element("p", "th-card-copy", "First consultation - proposed policy · 15 minutes · Free. This demo does not verify cross-platform eligibility."));
    if (session.status === "awaiting-payment") details.appendChild(D.element("p", "field-hint", "Payment is pending in this fictional example. A paid session cannot be confirmed before payment; this demo does not process payments."));
    if (session.status === "cancelled") details.appendChild(D.element("p", "field-hint", "Cancelled demo appointment. Its sample time is available again; no real calendar was changed."));
    if (session.proposal) details.appendChild(D.element("p", "th-proposal-feedback", "Reschedule preview: " + D.prettyDate(session.proposal.date) + " at " + session.proposal.time + ". Awaiting simulated user confirmation; the current time remains reserved."));
    if (!session.readOnly && ["scheduled", "confirmed", "reschedule-requested"].includes(session.status)) {
      const actions = D.element("div", "th-card-actions");
      if (session.status !== "reschedule-requested") {
        const complete = D.element("button", "secondary-button", "Mark completed"), noShow = D.element("button", "secondary-button", "Record no-show"), propose = D.element("button", "secondary-button", "Propose another time"), cancel = D.element("button", "secondary-button", "Cancel demo session");
        complete.type = noShow.type = propose.type = cancel.type = "button"; complete.dataset.completeSession = session.id; noShow.dataset.noShowSession = session.id; propose.dataset.proposeSession = session.id; cancel.dataset.cancelSession = session.id; actions.append(complete, noShow, propose, cancel);
      } else {
        actions.append(D.element("p", "field-hint", "Reschedule proposal is awaiting the booking owner. The original confirmed appointment remains active until the owner decides in their Personal or Family Portal."));
      }
      details.appendChild(actions);
      if (session.proposing && session.status !== "reschedule-requested") {
        const form = D.element("form", "th-proposal-form"), dateLabel = D.element("label", "", "Suggested date"), date = D.element("input"), timeLabel = D.element("label", "", "Suggested time"), time = D.element("input"), submit = D.element("button", "primary-button", "Preview proposal");
        form.dataset.sessionProposal = session.id; date.type = "date"; date.name = "date"; date.required = true; date.min = D.dayOffset(0); date.value = session.date;
        time.type = "time"; time.name = "time"; time.required = true; time.value = session.time; dateLabel.append(date); timeLabel.append(time); submit.type = "submit"; form.append(dateLabel, timeLabel, submit); details.appendChild(form);
      }
      if (session.format && session.format.toLowerCase().includes("online")) { details.appendChild(D.element("p", "field-hint", "Simulated online room. No media is transmitted or recorded.")); const room = D.element("button", "secondary-button", session.roomOpen ? "Close simulated session room" : "Start simulated session"); room.type = "button"; room.setAttribute("aria-expanded", String(Boolean(session.roomOpen))); room.addEventListener("click", () => { session.roomOpen = !session.roomOpen; render(); }); details.append(room); if (session.roomOpen) { const demoRoom = D.element("section", "th-demo-room"), status = D.element("p", "field-hint", "Local session room simulation. Nothing connects to a microphone, camera, or network."); demoRoom.setAttribute("aria-label", "Simulated online session room"); demoRoom.append(status); if (!String(session.label).toLowerCase().includes("group")) { [["Toggle simulated microphone", "Microphone simulation off"], ["Toggle simulated camera", "Camera simulation off"]].forEach(([label, initial]) => { const control = D.element("button", "secondary-button", initial); control.type = "button"; control.setAttribute("aria-pressed", "false"); control.setAttribute("aria-label", label); control.addEventListener("click", () => { const on = control.getAttribute("aria-pressed") !== "true"; control.setAttribute("aria-pressed", String(on)); control.textContent = label.includes("microphone") ? (on ? "Microphone simulation on" : "Microphone simulation off") : (on ? "Camera simulation on" : "Camera simulation off"); }); demoRoom.append(control); }); } details.append(demoRoom); } }
      if (session.format && session.format.toLowerCase().includes("in person") && session.clinicAddress) { const address = D.element("p", "field-hint", `Approved clinic: ${session.clinicAddress}`); details.append(address); const location = document.createElement("a"); location.className = "text-button"; location.href = "https://www.openstreetmap.org/search?query=" + encodeURIComponent(session.clinicAddress); location.target = "_blank"; location.rel = "noopener noreferrer"; location.textContent = "Open clinic location"; details.append(location); }
    }
    box.append(time, details); return box;
  }
  function render() {
    const range = active === "all" ? null : D.scheduleRange(scheduleDate, active === "today" ? "day" : active);
    const items = D.sessions.filter(session => !range || session.date >= range.from && session.date <= range.to);
    if (calendar) calendar.hidden = viewMode !== "calendar";
    list.hidden = viewMode !== "list";
    if (viewMode === "calendar" && calendar) { renderCalendar(items); return; }
    list.replaceChildren();
    if (!items.length) { list.appendChild(D.element("div", "empty-state compact-empty", "No sessions match this view.")); return; }
    items.sort((a, b) => (a.date + a.time).localeCompare(b.date + b.time)).forEach(session => list.appendChild(card(session)));
  }
  function renderCalendar(items) {
    calendar.replaceChildren();
    const controls = D.element("div", "th-calendar-controls"), title = D.element("h2", "", calendarMonth.toLocaleDateString(window.TherapistI18n?.lang() === "ar" ? "ar-JO" : "en", { month: "long", year: "numeric" }));
    const previous = D.element("button", "secondary-button", "Previous month"), next = D.element("button", "secondary-button", "Next month"); previous.type = next.type = "button";
    previous.addEventListener("click", () => { calendarMonth = new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() - 1, 1); render(); });
    next.addEventListener("click", () => { calendarMonth = new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() + 1, 1); render(); });
    controls.append(previous, title, next); calendar.append(controls);
    const grid = D.element("div", "th-calendar-grid"); grid.setAttribute("role", "grid");
    const weekdays = window.TherapistI18n?.lang() === "ar" ? ["الأحد","الاثنين","الثلاثاء","الأربعاء","الخميس","الجمعة","السبت"] : ["Sun","Mon","Tue","Wed","Thu","Fri","Sat"];
    weekdays.forEach(day => { const heading = D.element("div", "th-calendar-weekday", day); heading.setAttribute("role", "columnheader"); grid.append(heading); });
    const firstDay = calendarMonth.getDay(), dayCount = new Date(calendarMonth.getFullYear(), calendarMonth.getMonth() + 1, 0).getDate();
    for (let index = 0; index < firstDay; index++) { const blank = D.element("div", "th-calendar-day empty-calendar-day"); blank.setAttribute("role", "gridcell"); grid.append(blank); }
    for (let number = 1; number <= dayCount; number++) {
      const date = `${calendarMonth.getFullYear()}-${String(calendarMonth.getMonth()+1).padStart(2,"0")}-${String(number).padStart(2,"0")}`, cell = D.element("div", "th-calendar-day" + (date === D.dayOffset(0) ? " current-day" : "")); cell.setAttribute("role", "gridcell"); cell.append(D.element("strong", "th-calendar-date", String(number)));
      items.filter(session => session.date === date).sort((a,b) => a.time.localeCompare(b.time)).forEach(session => { const event = D.element("div", "th-calendar-event"); event.append(D.element("strong", "", session.time), D.element("span", "", `${session.label} · ${statusLabel(session.status)}`)); cell.append(event); });
      grid.append(cell);
    }
    calendar.append(grid);
  }
  document.querySelectorAll("[data-session-view]").forEach(button => button.addEventListener("click", () => { viewMode = button.dataset.sessionView; document.querySelectorAll("[data-session-view]").forEach(item => { const selected = item === button; item.classList.toggle("active", selected); item.setAttribute("aria-pressed", String(selected)); }); render(); }));
  document.querySelectorAll("[data-session-filter]").forEach(button => button.addEventListener("click", () => {
    active = button.dataset.sessionFilter;
    document.querySelectorAll("[data-session-filter]").forEach(item => { const selected = item === button; item.classList.toggle("active", selected); item.setAttribute("aria-pressed", String(selected)); });
    render();
  }));
  function movePeriod(direction) { const mode = active === "all" ? "day" : active === "today" ? "day" : active, date = new Date(scheduleDate + "T12:00:00Z"); if (mode === "week") date.setUTCDate(date.getUTCDate() + direction * 7); else if (mode === "month") date.setUTCMonth(date.getUTCMonth() + direction); else date.setUTCDate(date.getUTCDate() + direction); scheduleDate = date.toISOString().slice(0, 10); if (dateInput) dateInput.value = scheduleDate; calendarMonth = new Date(date.getUTCFullYear(), date.getUTCMonth(), 1); render(); }
  document.getElementById("session-period-previous")?.addEventListener("click", () => movePeriod(-1));
  document.getElementById("session-period-next")?.addEventListener("click", () => movePeriod(1));
  document.getElementById("session-period-today")?.addEventListener("click", () => { scheduleDate = D.dayOffset(0); calendarMonth = new Date(new Date().getFullYear(), new Date().getMonth(), 1); if (dateInput) dateInput.value = scheduleDate; render(); });
  dateInput?.addEventListener("change", () => { if (!D.scheduleRange(dateInput.value, "day")) { dateInput.value = scheduleDate; return; } scheduleDate = dateInput.value; const selected = new Date(scheduleDate + "T12:00:00Z"); calendarMonth = new Date(selected.getUTCFullYear(), selected.getUTCMonth(), 1); render(); });
  list.addEventListener("click", event => {
    const complete = event.target.closest("[data-complete-session]"), noShow = event.target.closest("[data-no-show-session]"), propose = event.target.closest("[data-propose-session]"), cancel = event.target.closest("[data-cancel-session]");
    const id = complete?.dataset.completeSession || noShow?.dataset.noShowSession || propose?.dataset.proposeSession || cancel?.dataset.cancelSession;
    if (!id) return;
    const session = D.sessions.find(item => item.id === id); if (!session) return;
    if (noShow) {
      session.status = "no-show"; session.noShowAt = new Date().toISOString(); session.refundPercent = 0;
      if (session.consultationRequestId) syncPortalSession(session, "no-show");
    } else if (complete) {
      session.status = "completed";
      const client = D.getClient(session.clientId); if (client) { client.lastSession = session.date; client.history.unshift({ date: session.date, label: session.label, status: "completed", summary: "Fictional sample session marked completed by the therapist demo." }); }
      if (session.consultationRequestId) { const request = D.requests.find(item => item.id === session.consultationRequestId); if (request) request.status = "completed"; }
      syncPortalSession(session,"complete");
    } else if (propose) session.proposing = !session.proposing;
    else if (cancel) { const reason=window.prompt("Document a cancellation reason (fictional text only):");if(reason===null||!reason.trim())return;if (!window.confirm(window.TherapistI18n?.t("Cancel this demo session?") || "Cancel this demo session?")) return; session.status = "cancelled"; session.cancellationReason=reason.trim();session.proposal = null; session.proposing = false;syncPortalSession(session,"cancel",reason.trim()); }
    D.persist(); render();
  });
  list.addEventListener("submit", event => {
    const form = event.target.closest("[data-session-proposal]"); if (!form) return;
    event.preventDefault(); if (!form.reportValidity()) return;
    const session = D.sessions.find(item => item.id === form.dataset.sessionProposal), date = form.elements.date.value, time = form.elements.time.value;
    if (date < D.dayOffset(0)) { window.alert(window.TherapistI18n?.t("Choose today or a future date.") || "Choose today or a future date."); return; }
    const slot = S?.validateAppointmentSlot(sharedScheduleRecords(), { date, time, durationMinutes: session?.duration || 50 }, therapistScheduleSettings(), [session?.id, session?.consultationRequestId, `shared-family-${session?.consultationRequestId}`, `shared-personal-${session?.consultationRequestId}`]); if (!slot?.ok) { window.alert(window.TherapistI18n?.t("This time is unavailable or overlaps another appointment.") || "This time is unavailable or overlaps another appointment."); return; }
    if (session) { if (session.sharedSource && !persistRescheduleProposal(session, date, time)) { window.alert(window.TherapistI18n?.t("The appointment changed in another portal. Refresh and try again.") || "The appointment changed in another portal. Refresh and try again."); return; } session.proposal = { date, time }; session.proposing = false; session.status = "reschedule-requested"; D.persist(); }
    render();
  });
  syncSharedSessions();
  window.addEventListener("storage", event => { if (["nafas.therapistBookings.v1", "nafas.familyConsultations.v1", S?.sharedKeys.groups].includes(event.key)) { syncSharedSessions(); render(); } });
  window.addEventListener("nafas:therapist-languagechange", render);
  render();
});
