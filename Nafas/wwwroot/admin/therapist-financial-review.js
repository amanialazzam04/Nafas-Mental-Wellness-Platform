"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const S = window.NafasTherapistState, A = window.NafasAdminState, summaries = document.getElementById("therapist-financial-summaries"), refunds = document.getElementById("therapist-refund-queue"), reviewsRoot = document.getElementById("therapist-review-queue");
  if (!S || !A || !summaries || !refunds || !reviewsRoot || !A.can("finance.manage")) return;
  let active = null; try { active = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (_) {}
  if (active?.role !== "admin") { [summaries, refunds, reviewsRoot].forEach(root => root.textContent = "Admin demo sign-in is required."); return; }
  const readArray = key => { try { const value = JSON.parse(localStorage.getItem(key) || "[]"); return Array.isArray(value) ? value : []; } catch (_) { return []; } };
  const writeArray = (key, rows) => { try { localStorage.setItem(key, JSON.stringify(rows)); return true; } catch (_) { return false; } };
  const money = value => `${Number(value || 0).toFixed(2)} JOD`;
  function renderSummaries() {
    summaries.replaceChildren();
    const accounts = (() => { try { return JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); } catch (_) { return {}; } })();
    const rows = S.readShared("transactions", []), config = S.readShared("commission", null), rate = config?.percent;
    Object.entries(accounts).filter(([, account]) => account?.role === "therapist").forEach(([email]) => {
      const ledger = S.calculateLedger(rows, email, rate), card = document.createElement("article"); card.className = "admin-record-card";
      const title = document.createElement("h3"); title.textContent = email;
      const details = document.createElement("p"); details.textContent = ledger.configured ? `Gross ${money(ledger.gross)} · Refunds ${money(ledger.refunds)} · Commission ${money(ledger.commission)} · Net ${money(ledger.net)} · Pending ${money(ledger.pending)}` : "Commission configuration or a historical commission snapshot is required to calculate net earnings.";
      card.append(title, details); summaries.append(card);
    });
    if (!summaries.children.length) summaries.textContent = "No therapist accounts or transaction records.";
  }
  function syncRefundToPortals(transaction, decision) {
    const booking = String(transaction.bookingId || ""), email = String(transaction.personalEmail || transaction.familyEmail || "").toLowerCase();
    if (transaction.source === "family-consultation" || transaction.familyEmail) {
      const all = readArray("nafas.familyConsultations.v1");
      writeArray("nafas.familyConsultations.v1", all.map(row => row.id === booking ? S.refundPortalFields(row, transaction, decision) : row));
      if (email) {
        const key = `nafas.family.v1:${email}:transactions`;
        try { const tx = JSON.parse(localStorage.getItem(key) || "[]"); if (Array.isArray(tx)) localStorage.setItem(key, JSON.stringify(tx.map(row => row.consultationId === booking ? S.refundPortalFields(row, transaction, decision) : row))); } catch (_) {}
      }
      return;
    }
    if (transaction.source === "group-session" || transaction.groupId) {
      for (let index = 0; index < localStorage.length; index++) {
        const key = localStorage.key(index); if (!key?.startsWith("nafas.personal.v1:") || !key.endsWith(":groupBookings")) continue;
        try { const envelope = JSON.parse(localStorage.getItem(key) || "null"), rows = envelope?.version === 1 && Array.isArray(envelope.data) ? envelope.data : []; localStorage.setItem(key, JSON.stringify({ version: 1, data: rows.map(row => row.id === booking ? S.refundPortalFields(row, transaction, decision) : row) })); } catch (_) {}
      }
      return;
    }
    const match = booking.match(/^([^:]+@[^:]+):(.*)$/); if (!match) return;
    const personalEmail = match[1], sourceId = match[2], key = `nafas.personal.v1:${personalEmail}:individualBookings`;
    try { const envelope = JSON.parse(localStorage.getItem(key) || "null"), rows = envelope?.version === 1 && Array.isArray(envelope.data) ? envelope.data : []; localStorage.setItem(key, JSON.stringify({ version: 1, data: rows.map(row => String(row.id) === sourceId ? S.refundPortalFields(row, transaction, decision) : row) })); } catch (_) {}
  }
  function renderRefunds() {
    refunds.replaceChildren(); const rows = S.readShared("transactions", []);
    rows.filter(row => ["refund-requested", "refund-pending-admin", "refund-exception-review"].includes(row.status)).forEach(row => {
      const card = document.createElement("article"), title = document.createElement("h3"), copy = document.createElement("p"); title.textContent = row.therapistEmail || "Therapist";
      copy.textContent = `${row.source || "individual session"} · ${money(row.amountJod)} · ${row.refundPercent == null ? "exceptional amount requires Admin decision" : `requested ${row.refundPercent}%`} · ${row.refundReason || "No reason supplied"}`; card.append(title, copy);
      let amountInput = null;
      if (row.refundPercent == null) { const label = document.createElement("label"); label.textContent = "Approved refund percentage (0–100)"; amountInput = document.createElement("input"); amountInput.type = "number"; amountInput.min = "0"; amountInput.max = "100"; amountInput.step = "1"; amountInput.required = true; label.append(amountInput); card.append(label); }
      [["approve", "Approve refund"], ["reject", "Reject request"]].forEach(([action, label]) => { const button = document.createElement("button"); button.type = "button"; button.className = action === "approve" ? "primary-button" : "secondary-button"; button.textContent = label; button.addEventListener("click", () => {
        if (action === "approve" && amountInput && (!amountInput.value || !amountInput.reportValidity())) return;
        const reason = window.prompt(action === "approve" ? "Document the refund decision reason" : "Document why the refund request is rejected"); if (!reason?.trim()) return;
        const latest = S.readShared("transactions", []), current = latest.find(item => item.id === row.id); if (!current) return;
        const updated = S.transitionRefund(current, action, amountInput ? Number(amountInput.value) : undefined); if (!updated) return;
        updated.refundDecisionReason = reason.trim().slice(0, 500);
        const decision = action === "approve" ? "approved" : "rejected";
        if (!S.writeShared("transactions", latest.map(item => item.id === row.id ? updated : item))) return;
        syncRefundToPortals(updated, decision); A.recordAudit({ action: `finance.refund.${decision}`, targetId: row.id, reason: updated.refundDecisionReason, previousStatus: current.status, newStatus: updated.status }); render();
      }); card.append(button); }); refunds.append(card);
    });
    if (!refunds.children.length) refunds.textContent = "No refund or exception requests.";
  }
  function reviewSources() { return [["nafas.therapistReviews.v1", readArray("nafas.therapistReviews.v1")]]; }
  function renderReviews() {
    reviewsRoot.replaceChildren(); let count = 0;
    if (!A.can("moderation.manage")) { reviewsRoot.textContent = "Review moderation is outside your assigned role."; return; }
    reviewSources().forEach(([key, rows]) => rows.forEach(review => {
      count++; const card = document.createElement("article"), title = document.createElement("h3"), copy = document.createElement("p"); title.textContent = `${review.therapistName || review.therapistEmail || "Therapist"} · ${Number(review.rating)}/5`;
      copy.textContent = `${review.comment || "No written comment"} · ${review.visibility === "hidden" ? "Hidden" : review.status === "hidden" ? "Hidden" : "Published"}`; card.append(title, copy);
      const hidden = review.visibility === "hidden" || review.status === "hidden", button = document.createElement("button"); button.type = "button"; button.className = "secondary-button"; button.textContent = hidden ? "Restore review" : "Hide review";
      button.addEventListener("click", () => { const latest = readArray(key), current = latest.find(item => item.id === review.id); if (!current) return; const changed = S.moderateReview(current, hidden ? "restore" : "hide", hidden ? "" : (window.prompt("Reason for hiding this review") || "Inappropriate content")); if (!changed) return; writeArray(key, latest.map(item => item.id === review.id ? changed : item)); renderReviews(); }); card.append(button); reviewsRoot.append(card);
    }));
    if (!count) reviewsRoot.textContent = "No therapist reviews have been submitted.";
  }
  function render() { renderSummaries(); renderRefunds(); renderReviews(); }
  window.addEventListener("storage", event => { if (["nafas.therapistTransactions.v1", "nafas.therapistCommissionConfig.v1", "nafas.therapistReviews.v1", "nafas.familyConsultationReviews.v1"].includes(event.key)) render(); });
  render();
});
