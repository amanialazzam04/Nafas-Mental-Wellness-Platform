"use strict";
document.documentElement.dataset.adminPage = "sessions-consultations";
document.addEventListener("DOMContentLoaded", function () {
  const A = window.NafasAdminState, T = window.NafasTherapistState, search = document.getElementById("session-admin-search"), type = document.getElementById("session-admin-type"), status = document.getElementById("session-admin-status"), root = document.getElementById("admin-session-records"), historyRoot = document.getElementById("admin-session-history"); if (!A?.can("sessions.manage")) return;
  const read = (key, fallback = []) => A.read(key, fallback), write = (key, rows) => A.write(key, rows), array = key => { const rows = read(key, []); return Array.isArray(rows) ? rows : []; };
  function sessions() { return [...array("nafas.therapistBookings.v1").map(row => ({ ...row, kind: "Personal", owner: row.personalEmail })), ...array("nafas.familyConsultations.v1").map(row => ({ ...row, kind: "Family", owner: row.familyEmail })), ...array("nafas.publishedGroupSessions.v1").map(row => ({ ...row, kind: "Group", owner: "Group participants" }))]; }
  function dateTime(row) { const value = row.startsAt || `${row.date || ""}T${row.time || "00:00"}`; return value; }
  function paid(row) { return row.paidAt || row.paymentStatus === "simulated-succeeded" || row.status === "confirmed" && Number(row.priceSnapshotJod ?? row.priceJod ?? 0) > 0 && row.paidAt; }
  function createRefundRequest(row, kind) {
    const rows = array("nafas.therapistTransactions.v1"), id = kind === "Group" ? null : kind === "Family" ? `family-${row.id}` : `booking-${row.id}`;
    if (kind === "Group") return;
    let tx = rows.find(item => item.id === id || item.bookingId === row.id || item.bookingId === `${row.personalEmail}:${row.sourceId}`);
    if (!tx) { tx = { id: id || `admin-${kind}-${row.id}`, bookingId: row.id, therapistEmail: row.therapistEmail, personalEmail: row.personalEmail, familyEmail: row.familyEmail, source: kind === "Family" ? "family-consultation" : "individual-session", amountJod: Number(row.priceSnapshotJod ?? row.priceJod ?? 0), commissionPercent: row.commissionPercent ?? null, commissionSnapshotConfigured: row.commissionSnapshotConfigured === true, status: "pending", paidAt: row.paidAt, demo: true }; rows.push(tx); }
    if (tx.refundId || tx.refundDecision) return;
    tx.status = "refund-exception-review"; tx.refundPercent = null; tx.refundAmountJod = 0; tx.refundReason = "Admin cancellation requires Finance review under the approved refund policy."; write("nafas.therapistTransactions.v1", rows);
  }
  function cancelGroupSeats(group, reason, timestamp) {
    const transactions = array("nafas.therapistTransactions.v1");
    for (let index = 0; index < localStorage.length; index++) {
      const key = localStorage.key(index); if (!key?.startsWith("nafas.personal.v1:") || !key.endsWith(":groupBookings")) continue;
      try {
        const envelope = JSON.parse(localStorage.getItem(key) || "null"), bookings = envelope?.version === 1 && Array.isArray(envelope.data) ? envelope.data : [];
        const updated = bookings.map(booking => {
          if (booking.groupId !== group.id || ["cancelled", "declined"].includes(booking.status)) return booking;
          const isPaid = Boolean(booking.paidAt || booking.paymentStatus === "simulated-succeeded"), transactionId = `group-${group.id}-${booking.id}`;
          if (isPaid) { let tx = transactions.find(item => item.id === transactionId); if (!tx) { const amount = Number(booking.priceSnapshotJod ?? group.approvedPriceJod ?? group.priceJod); if (Number.isFinite(amount) && amount > 0) { tx = { id: transactionId, bookingId: booking.id, groupId: group.id, therapistEmail: group.therapistEmail, personalEmail: key.slice("nafas.personal.v1:".length, -":groupBookings".length), source: "group-session", amountJod: amount, commissionPercent: group.commissionPercent ?? null, commissionSnapshotConfigured: group.commissionSnapshotConfigured === true, status: "pending", paidAt: booking.paidAt, demo: true }; transactions.push(tx); } } if (tx && !tx.refundId && !tx.refundDecision) { tx.status = "refund-exception-review"; tx.refundPercent = null; tx.refundAmountJod = 0; tx.refundReason = "Admin cancelled the group; Finance must review the refund under the approved policy."; } }
          return { ...booking, status: "cancelled", cancellationInitiator: "admin", cancellationReason: reason, cancelledAt: timestamp, ...(isPaid ? { paymentStatus: "refund-pending-admin", refundPercent: null } : {}) };
        });
        if (updated.some((booking, i) => booking !== bookings[i])) localStorage.setItem(key, JSON.stringify({ version: 1, data: updated }));
      } catch (_) {}
    }
    write("nafas.therapistTransactions.v1", transactions);
  }
  function cancel(item) {
    const reason = prompt("Document why the Admin is cancelling this session"); if (!reason?.trim() || !confirm(`Cancel ${item.kind} session ${item.id}? The booking owner will be notified.`)) return;
    const timestamp = new Date().toISOString(), previousStatus = item.status;
    if (item.kind === "Personal") {
      const rows = array("nafas.therapistBookings.v1"), current = rows.find(row => row.id === item.id), next = current && A.transitionAdminCancellation(current, reason, timestamp); if (!next) return; if (!write("nafas.therapistBookings.v1", rows.map(row => row.id === item.id ? next : row))) return; if (paid(current)) createRefundRequest(current, item.kind);
    } else if (item.kind === "Family") {
      const rows = array("nafas.familyConsultations.v1"), current = rows.find(row => row.id === item.id), next = current && A.transitionAdminCancellation(current, reason, timestamp); if (!next) return; if (!write("nafas.familyConsultations.v1", rows.map(row => row.id === item.id ? next : row))) return; if (paid(current)) createRefundRequest(current, item.kind);
    } else {
      const groups = array("nafas.publishedGroupSessions.v1"), group = groups.find(row => row.id === item.id); if (!group || group.status !== "published") return; group.status = "cancelled"; group.cancelledAt = timestamp; group.cancellationReason = reason.trim(); if (!write("nafas.publishedGroupSessions.v1", groups)) return;
      const rooms = array("nafas.groupRooms.v1"), room = rooms.find(row => row.groupId === group.id); if (room?.status === "open") { const participants = Object.fromEntries(Object.entries(room.participants || {}).map(([id, person]) => [id, { ...person, joined: false }])), closed = { ...room, status: "ended", endedAt: timestamp, participants }; write("nafas.groupRooms.v1", rooms.map(row => row.groupId === group.id ? closed : row)); }
      cancelGroupSeats(group, reason.trim(), timestamp);
    }
    const actions = array("nafas.adminSessionActions.v1"), entry = { id: `session-action-${Date.now().toString(36)}`, sessionId: item.id, type: item.kind, action: "cancel", administrator: A.activeAccount().email, reason: reason.trim().slice(0, 500), previousStatus, newStatus: paid(item) ? "refund-requested" : "cancelled", timestamp }; actions.push(entry); write("nafas.adminSessionActions.v1", actions.slice(-500)); A.recordAudit({ action: "session.cancel", targetId: `${item.kind}:${item.id}`, reason: entry.reason, previousStatus, newStatus: entry.newStatus }, { timestamp });
    if (item.owner && item.owner !== "Group participants") { const key = `nafas.adminUserNotices.v1:${item.owner.toLowerCase()}`, notices = read(key, []); notices.push({ id: entry.id, type: "session-cancelled", message: `Session cancelled by Admin: ${reason.trim()}`, createdAt: timestamp }); write(key, notices.slice(-100)); }
    render();
  }
  function render() {
    const query = search.value.trim().toLowerCase(), kind = type.value, wanted = status.value, records = sessions().filter(row => (kind === "all" || row.kind === kind) && (wanted === "all" || row.status === wanted) && (!query || `${row.id} ${row.therapistEmail || ""} ${row.owner || ""} ${row.kind}`.toLowerCase().includes(query))).sort((a, b) => dateTime(a).localeCompare(dateTime(b)));
    root.replaceChildren(); if (!records.length) root.textContent = "No shared session records match these filters.";
    records.forEach(row => { const card = document.createElement("article"), heading = document.createElement("h3"), details = document.createElement("p"); card.className = "admin-record-card"; heading.textContent = `${row.kind} · ${row.id}`; details.textContent = `${row.therapistName || row.therapistEmail || "Therapist unavailable"} · ${row.owner || "Owner unavailable"} · ${dateTime(row)} · Payment: ${row.paymentStatus || (paid(row) ? "simulated-succeeded" : "not paid/unknown")} · Status: ${row.status} · Refund: ${row.refundStatus || row.refundDecision || "none"}`; card.append(heading, details); if (row.rescheduleStatus === "pending-user-confirmation" || row.status === "reschedule-proposed") card.append(Object.assign(document.createElement("p"), { textContent: "A proposed time is waiting for the booking owner; Admin cannot accept it." })); if (["confirmed", "published", "pending-therapist-approval", "pending", "approved-awaiting-payment", "reschedule-proposed"].includes(row.status)) { const button = document.createElement("button"); button.type = "button"; button.className = "secondary-button"; button.textContent = "Cancel session"; button.addEventListener("click", () => cancel(row)); card.append(button); } root.append(card); });
    const actions = array("nafas.adminSessionActions.v1").slice().sort((a, b) => b.timestamp.localeCompare(a.timestamp)); historyRoot.replaceChildren(); if (!actions.length) historyRoot.textContent = "No Admin cancellation or dispute history."; actions.forEach(item => { const row = document.createElement("p"); row.textContent = `${item.type} ${item.sessionId} · ${item.previousStatus} → ${item.newStatus} · ${item.reason} · ${item.timestamp}`; historyRoot.append(row); });
  }
  [search, type, status].forEach(control => control.addEventListener(control === search ? "input" : "change", render)); window.addEventListener("storage", event => { if (["nafas.therapistBookings.v1", "nafas.familyConsultations.v1", "nafas.publishedGroupSessions.v1", "nafas.therapistTransactions.v1", "nafas.adminSessionActions.v1"].includes(event.key)) render(); }); render();
});
