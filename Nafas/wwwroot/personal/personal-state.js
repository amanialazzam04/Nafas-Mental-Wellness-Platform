(function () {
  "use strict";
  const prefix = "nafas.personal.v1:";
  const activeKey = "nafas.activeDemoAccount.v1";

  function activeUserId() {
    try {
      const account = JSON.parse(sessionStorage.getItem(activeKey) || "null");
      if (!account || account.role !== "user" || typeof account.email !== "string") return null;
      const email = account.email.trim().toLowerCase();
      return email || null;
    } catch (_) {
      return null;
    }
  }

  function keyFor(namespace) {
    const id = activeUserId();
    if (!id || typeof namespace !== "string" || !/^[a-zA-Z0-9._-]+$/.test(namespace)) return null;
    return prefix + id + ":" + namespace;
  }

  function read(namespace, fallback) {
    const key = keyFor(namespace);
    if (!key) return fallback;
    try {
      const value = localStorage.getItem(key);
      return value === null ? fallback : JSON.parse(value);
    } catch (_) {
      return fallback;
    }
  }

  function write(namespace, value) {
    const key = keyFor(namespace);
    if (!key) return false;
    try {
      localStorage.setItem(key, JSON.stringify(value));
      return true;
    } catch (_) {
      return false;
    }
  }

  function update(namespace, fallback, updater) {
    if (typeof updater !== "function") return null;
    const current = read(namespace, fallback);
    let next;
    try { next = updater(current); } catch (_) { return null; }
    return write(namespace, next) ? next : null;
  }

  function onboardingRoute(account) {
    return account && account.role === "user" && account.onboardingStatus === "pending" ? "onboarding" : "dashboard";
  }

  function localDay(date) {
    const value = date instanceof Date ? date : new Date();
    if (Number.isNaN(value.getTime())) return "";
    const year = String(value.getFullYear()).padStart(4, "0");
    const month = String(value.getMonth() + 1).padStart(2, "0");
    const day = String(value.getDate()).padStart(2, "0");
    return year + "-" + month + "-" + day;
  }

  function progressFor(record, activityIds) {
    const source = record && record.activities && typeof record.activities === "object" ? record.activities : {};
    const ids = Array.isArray(activityIds) ? [...new Set(activityIds.filter(id => typeof id === "string" && id))] : [];
    const activities = {};
    ids.forEach(id => { activities[id] = source[id] === true; });
    const total = ids.length;
    const completed = Object.values(activities).filter(Boolean).length;
    return { completed, total, percentage: total ? Math.round(completed / total * 100) : 0, activities };
  }

  function upsertById(items, item) {
    const list = Array.isArray(items) ? items : [];
    if (!item || typeof item !== "object" || !item.id) return list.slice();
    const index = list.findIndex(existing => existing && existing.id === item.id);
    if (index < 0) return [...list, item];
    return list.map((existing, current) => current === index ? item : existing);
  }

  function groupConversationsByMode(items) {
    const grouped = { emotional: [], educational: [], routine: [] };
    (Array.isArray(items) ? items : []).forEach(item => {
      if (item && Object.prototype.hasOwnProperty.call(grouped, item.mode)) grouped[item.mode].push(item);
    });
    return grouped;
  }

  function hasPaidMembership(subscription, now) {
    const currentTime = Number.isFinite(now) ? now : Date.now();
    if (!subscription || !["active-subscription", "cancelled-active"].includes(subscription.status)) return false;
    const end = Date.parse(subscription.periodEndsAt || "");
    return Number.isFinite(end) && end > currentTime;
  }

  function refundPercentage(millisecondsUntilStart, reason) {
    if (reason === "exceptional") return null;
    if (["therapist-cancellation", "technical-failure"].includes(reason)) return 100;
    if (!Number.isFinite(millisecondsUntilStart) || millisecondsUntilStart <= 0) return 0;
    return millisecondsUntilStart >= 24 * 60 * 60 * 1000 ? 100 : 50;
  }

  function transitionBooking(booking, action, now, proposal) {
    if (!booking || typeof booking !== "object") return null;
    const currentTime = Number.isFinite(now) ? now : Date.now();
    const next = { ...booking };
    const canCancel = ["pending-therapist-approval", "proposed-time", "approved-awaiting-payment", "confirmed"].includes(booking.status);
    if (action === "approve" && booking.status === "pending-therapist-approval") next.status = "approved-awaiting-payment";
    else if (action === "propose-time" && booking.status === "pending-therapist-approval") next.status = "proposed-time";
    else if (action === "confirm-proposed-time" && booking.status === "proposed-time") {
      if (booking.proposedDate) next.date = booking.proposedDate;
      if (booking.proposedTime) next.time = booking.proposedTime;
      next.status = booking.rescheduleProposal ? "confirmed" : "approved-awaiting-payment";
      if (booking.rescheduleProposal) { next.rescheduleStatus = "accepted"; next.rescheduleAcceptedAt = new Date(currentTime).toISOString(); }
      delete next.proposedDate; delete next.proposedTime; delete next.rescheduleProposal;
    }
    else if (action === "decline-proposal" && booking.status === "proposed-time") {
      next.status = booking.rescheduleProposal ? "confirmed" : "declined";
      delete next.proposedDate; delete next.proposedTime; delete next.rescheduleProposal;
    }
    else if (action === "request-reschedule" && booking.status === "confirmed") { next.rescheduleStatus = "pending-therapist-approval"; next.rescheduleRequestedAt = new Date(currentTime).toISOString(); }
    else if (action === "propose-reschedule" && booking.status === "confirmed" && booking.rescheduleStatus === "pending-therapist-approval") {
      const proposedStart = Date.parse(`${proposal?.date || ""}T${proposal?.time || ""}`);
      if (!Number.isFinite(proposedStart) || proposedStart <= currentTime) return null;
      next.status = "proposed-time"; next.rescheduleProposal = true; next.proposedDate = proposal.date; next.proposedTime = proposal.time;
    }
    else if (action === "pay" && booking.status === "approved-awaiting-payment") { next.status = "confirmed"; next.paidAt = new Date(currentTime).toISOString(); }
    else if (action === "decline" && ["pending-therapist-approval", "proposed-time"].includes(booking.status)) next.status = "declined";
    else if (action === "complete" && booking.status === "confirmed") next.status = "completed";
    else if (action === "cancel" && canCancel) {
      const start = Date.parse(`${booking.date || ""}T${booking.time || "00:00"}`);
      const percent = refundPercentage(start - currentTime, booking.problemReport);
      next.status = "cancelled";
      next.refundPercentage = booking.paidAt ? percent : 0;
      next.refundStatus = booking.paidAt ? percent === null ? "admin-review" : `${percent}% mock refund requested` : "not-paid";
      next.cancelledAt = new Date(currentTime).toISOString();
    } else return null;
    next.updatedAt = new Date(currentTime).toISOString();
    return next;
  }

  function normalizeGroupEntry(entry) {
    const source = entry && typeof entry === "object" ? entry : {};
    return {
      confirmed: Array.isArray(source.confirmed) ? source.confirmed.slice() : [],
      confirmedCount: Number.isFinite(source.confirmed) ? Math.max(0, source.confirmed) : Math.max(0, Number(source.confirmedCount) || 0),
      holds: Array.isArray(source.holds) ? source.holds.filter(hold => hold && hold.bookingId) : [],
      waitlist: Array.isArray(source.waitlist) ? source.waitlist.slice() : []
    };
  }

  function joinGroupQueue(ledger, groupId, bookingId, capacity, now) {
    if (!groupId || !bookingId) return { ledger: ledger || {}, status: "invalid", position: 0 };
    const next = ledger && typeof ledger === "object" && !Array.isArray(ledger) ? { ...ledger } : {};
    const entry = normalizeGroupEntry(next[groupId]);
    const currentTime = Number.isFinite(now) ? now : Date.now();
    entry.holds = entry.holds.filter(hold => Number(hold.expiresAt) > currentTime);
    const allIds = [...entry.confirmed, ...entry.holds.map(hold => hold.bookingId), ...entry.waitlist];
    if (allIds.includes(bookingId)) return { ledger: next, status: "duplicate", position: 0 };
    const limit = Math.max(0, Number(capacity) || 0);
    const occupied = entry.confirmedCount + entry.confirmed.length + entry.holds.length;
    let status = "pending-therapist-approval", position = 0;
    if (occupied >= limit) { status = "waitlisted"; entry.waitlist.push(bookingId); position = entry.waitlist.length; }
    else entry.holds.push({ bookingId, expiresAt: currentTime + 2 * 60 * 60 * 1000 });
    next[groupId] = entry;
    return { ledger: next, status, position };
  }

  function offerNextGroupSeat(ledger, groupId, startsAt, capacity, now) {
    const next = ledger && typeof ledger === "object" && !Array.isArray(ledger) ? { ...ledger } : {};
    const entry = normalizeGroupEntry(next[groupId]);
    const currentTime = Number.isFinite(now) ? now : Date.now();
    const start = Date.parse(startsAt || "");
    const occupied = entry.confirmedCount + entry.confirmed.length + entry.holds.filter(hold => Number(hold.expiresAt) > currentTime).length;
    const limit = Math.max(0, Number(capacity) || 0);
    if (!Number.isFinite(start) || start <= currentTime || occupied >= limit || !entry.waitlist.length) return { ledger: next, bookingId: null, expiresAt: null };
    const bookingId = entry.waitlist.shift();
    const expiresAt = Math.min(currentTime + 2 * 60 * 60 * 1000, start);
    entry.holds = entry.holds.filter(hold => Number(hold.expiresAt) > currentTime);
    entry.holds.push({ bookingId, expiresAt });
    next[groupId] = entry;
    return { ledger: next, bookingId, expiresAt };
  }

  function confirmGroupSeat(ledger, groupId, bookingId, capacity, now) {
    const next = ledger && typeof ledger === "object" && !Array.isArray(ledger) ? { ...ledger } : {};
    const entry = normalizeGroupEntry(next[groupId]);
    const currentTime = Number.isFinite(now) ? now : Date.now();
    const holdIndex = entry.holds.findIndex(hold => hold.bookingId === bookingId && Number(hold.expiresAt) > currentTime);
    const limit = Math.max(0, Number(capacity) || 0);
    const otherHolds = entry.holds.filter((hold, index) => index !== holdIndex && Number(hold.expiresAt) > currentTime).length;
    const occupied = entry.confirmedCount + entry.confirmed.length + otherHolds;
    if (entry.confirmed.includes(bookingId)) return { ledger: next, status: "duplicate" };
    if (holdIndex < 0 || occupied >= limit) {
      entry.holds = entry.holds.filter(hold => hold.bookingId !== bookingId);
      if (!entry.waitlist.includes(bookingId)) entry.waitlist.push(bookingId);
      next[groupId] = entry;
      return { ledger: next, status: "waitlisted" };
    }
    entry.holds.splice(holdIndex, 1);
    entry.confirmed.push(bookingId);
    next[groupId] = entry;
    return { ledger: next, status: "confirmed" };
  }

  function releaseGroupSeat(ledger, groupId, bookingId) {
    const next = ledger && typeof ledger === "object" && !Array.isArray(ledger) ? { ...ledger } : {};
    const entry = normalizeGroupEntry(next[groupId]);
    const before = entry.confirmed.length + entry.holds.length + entry.waitlist.length;
    entry.confirmed = entry.confirmed.filter(id => id !== bookingId);
    entry.holds = entry.holds.filter(hold => hold.bookingId !== bookingId);
    entry.waitlist = entry.waitlist.filter(id => id !== bookingId);
    const released = before !== entry.confirmed.length + entry.holds.length + entry.waitlist.length;
    next[groupId] = entry;
    return { ledger: next, released };
  }

  window.NafasPersonalState = { userId: activeUserId, read, write, update, localDay, onboardingRoute, progressFor, upsertById, groupConversationsByMode, hasPaidMembership, refundPercentage, transitionBooking, joinGroupQueue, offerNextGroupSeat, confirmGroupSeat, releaseGroupSeat };
})();



