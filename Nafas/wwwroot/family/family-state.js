"use strict";

(function () {
  const prefix = "nafas.family.v1:";
  const activeKey = "nafas.activeDemoAccount.v1";
  const sharedKeys = {
    connections: "nafas.familyConnectionRequests.v1",
    summaries: "nafas.familySharedWellness.v1",
    supportMessages: "nafas.supportMessages.v1",
    notifications: "nafas.notifications.v1",
    consultations: "nafas.familyConsultations.v1",
    transactions: "nafas.familyTransactions.v1",
    familyConfig: "nafas.familySubscriptionConfig.v1",
    familySafetyNotifications: "nafas.familySafetyNotifications.v1",
    consultationReviews: "nafas.familyConsultationReviews.v1"
  };

  function activeAccount() {
    try {
      const value = JSON.parse(sessionStorage.getItem(activeKey) || "null");
      if (!value || !["family", "user"].includes(value.role) || typeof value.email !== "string") return null;
      const email = value.email.trim().toLowerCase();
      return email ? { ...value, email } : null;
    } catch (_) { return null; }
  }
  function userId() { return activeAccount()?.email || null; }
  function keyFor(namespace) {
    const account = activeAccount();
    if (!account || account.role !== "family" || typeof namespace !== "string" || !/^[a-zA-Z0-9._-]+$/.test(namespace)) return null;
    return prefix + account.email + ":" + namespace;
  }
  function read(namespace, fallback) {
    const key = keyFor(namespace);
    if (!key) return fallback;
    try { const value = localStorage.getItem(key); return value === null ? fallback : JSON.parse(value); }
    catch (_) { return fallback; }
  }
  function write(namespace, value) {
    const key = keyFor(namespace);
    if (!key) return false;
    try { localStorage.setItem(key, JSON.stringify(value)); return true; }
    catch (_) { return false; }
  }
  function update(namespace, fallback, updater) {
    if (typeof updater !== "function") return null;
    const next = updater(read(namespace, fallback));
    return write(namespace, next) ? next : null;
  }
  function readShared(name, fallback) {
    const key = sharedKeys[name];
    if (!key) return fallback;
    try { const value = localStorage.getItem(key); return value === null ? fallback : JSON.parse(value); }
    catch (_) { return fallback; }
  }
  function writeShared(name, value) {
    const key = sharedKeys[name];
    if (!key) return false;
    try { localStorage.setItem(key, JSON.stringify(value)); return true; }
    catch (_) { return false; }
  }
  function isSubscriptionActive(subscription, now) {
    const time = Number.isFinite(now) ? now : Date.now();
    if (!subscription || !["active", "cancelled-active"].includes(subscription.status)) return false;
    const end = Date.parse(subscription.expiresAt || subscription.periodEndsAt || "");
    return Number.isFinite(end) && end > time;
  }
  function hasWellnessConsent(connection) {
    const permissions = connection?.permissions || {};
    return permissions.wellness === true || permissions.wellnessSharing === true || permissions.mood === true || permissions.activities === true;
  }
  function canViewWellness(connection, subscription, now) {
    return Boolean(connection && ["accepted", "connected"].includes(connection.status) && hasWellnessConsent(connection) && isSubscriptionActive(subscription, now));
  }
  function canSendSupport(connection, messages, now, limit) {
    const account = activeAccount();
    if (!account || account.role !== "family" || !connection || !["accepted", "connected"].includes(connection.status)) return false;
    const permissions = connection.permissions || {};
    if (permissions.supportMessages !== true && permissions.support !== true) return false;
    const cap = Number.isInteger(limit) && limit > 0 ? limit : 3;
    const date = new Date(Number.isFinite(now) ? now : Date.now()).toISOString().slice(0, 10);
    const sentToday = (Array.isArray(messages) ? messages : []).filter(message => message && message.senderEmail === account.email && message.connectionId === connection.id && String(message.createdAt || "").slice(0, 10) === date).length;
    return sentToday < cap;
  }
  function appreciate(message, timestamp) {
    if (!message || typeof message !== "object" || message.appreciationAt) return null;
    return { ...message, appreciationAt: timestamp || new Date().toISOString() };
  }
  function authorizedSafetyNotifications(connections, notifications, familyEmail) {
    const email = String(familyEmail || "").trim().toLowerCase();
    if (!email) return [];
    const linked = Array.isArray(connections) ? connections : [];
    return (Array.isArray(notifications) ? notifications : []).filter(item => {
      if (!item || String(item.familyEmail || "").trim().toLowerCase() !== email) return false;
      return linked.some(connection => connection?.id === item.connectionId && String(connection.familyEmail || "").trim().toLowerCase() === email && connection.status === "accepted" && connection.trustedContact?.status === "accepted" && connection.trustedContact?.alertsEnabled === true);
    });
  }

  window.NafasFamilyState = {
    activeAccount, userId, read, write, update, sharedKeys, readShared, writeShared,
    isSubscriptionActive, hasWellnessConsent, canViewWellness, canSendSupport, appreciate, authorizedSafetyNotifications
  };
})();
