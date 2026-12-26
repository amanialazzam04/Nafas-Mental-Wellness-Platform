"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const storageKey = "nafas.frontendDemoAccounts.v1";
  const activeKey = "nafas.activeDemoAccount.v1";
  let active = null;
  let accounts = {};
  try { active = JSON.parse(sessionStorage.getItem(activeKey) || "null"); } catch (_) {}
  if (!active || active.role !== "user" || !active.email) return;

  const email = String(active.email).trim().toLowerCase();
  try {
    const stored = JSON.parse(localStorage.getItem(storageKey) || "{}");
    if (stored && typeof stored === "object" && !Array.isArray(stored)) accounts = stored;
  } catch (_) {}
  const account = accounts[email] || (accounts[email] = { role: "user" });
  let subscription = account.subscription;
  if (!subscription || typeof subscription !== "object") subscription = { status: "free", plan: "free", trialUsed: false, billingHistory: [] };
  if (subscription.status === "trial") subscription.status = "trial-active";
  if (subscription.status === "active") subscription.status = "active-subscription";
  if (subscription.status === "expired") subscription.status = subscription.expiredSource === "trial" ? "trial-expired" : "expired-subscription";
  if (subscription.status === "cancelled" && subscription.periodEndsAt && new Date(subscription.periodEndsAt).getTime() > Date.now()) subscription.status = "cancelled-active";
  if (subscription.status === "cancelled" && !subscription.periodEndsAt) subscription.status = "free";
  subscription.plan = subscription.plan === "premium" || subscription.plan === "ai-plus" ? "ai-plus" : "free";
  const priceConfig = (() => { try { return JSON.parse(localStorage.getItem("nafas.subscriptionPricing.v1") || "null"); } catch (_) { return null; } })();
  const monthlyPrice = Number.isFinite(Number(priceConfig?.monthlyJod)) && Number(priceConfig.monthlyJod) > 0 ? Number(priceConfig.monthlyJod) : null;
  const yearlyPrice = Number.isFinite(Number(priceConfig?.yearlyJod)) && Number(priceConfig.yearlyJod) > 0 ? Number(priceConfig.yearlyJod) : null;
  const frequencySelect = document.getElementById("subscription-billing-frequency");
  const cancelRenewalButton = document.getElementById("subscription-cancel-renewal");
  const priceForFrequency = frequency => frequency === "yearly" ? yearlyPrice : monthlyPrice;
  function selectedFrequency() { return frequencySelect?.value === "yearly" ? "yearly" : "monthly"; }
  function selectedPrice() { return priceForFrequency(selectedFrequency()); }
  subscription.trialUsed = Boolean(subscription.trialUsed || subscription.trialStartedAt || ["trial-active", "trial-expired"].includes(subscription.status));
  subscription.billingHistory = Array.isArray(subscription.billingHistory) ? subscription.billingHistory.slice(-30) : [];
  account.subscription = subscription;

  const dashboard = document.getElementById("subscription-dashboard-summary");
  const profile = document.getElementById("subscription");
  const action = document.getElementById("subscription-action");
  const trialButton = document.getElementById("start-trial-button");
  const feedback = document.getElementById("subscription-feedback");
  const premiumCopy = document.querySelector("[data-premium-feature-copy]");
  const dialog = document.getElementById("subscription-checkout-dialog");
  const checkoutFeedback = document.getElementById("checkout-feedback");
  const renewalConsent = document.getElementById("subscription-renewal-consent");
  if (!dashboard && !profile && !document.querySelector("[data-ai-plus-status]")) return;

  const t = value => window.NafasPersonalI18n?.t(value) || value;
  const clone = value => JSON.parse(JSON.stringify(value));
  const language = () => window.NafasPersonalI18n?.getLanguage() === "ar" ? "ar-JO" : "en-US";
  const dateTime = value => {
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? "—" : date.toLocaleString(language(), { year: "numeric", month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
  };
  const formatPrice = amount => `${Number(amount).toFixed(2)} ${t("JOD")}`;
  const replaceTokens = (template, values) => Object.entries(values).reduce((text, [key, value]) => text.replaceAll(`{${key}}`, value), t(template));
  function persist() {
    try { localStorage.setItem(storageKey, JSON.stringify(accounts)); return true; }
    catch (_) { return false; }
  }
  persist();
  function setFeedback(message) { if (feedback) feedback.textContent = t(message); }
  function hasTrialAccess(now = Date.now()) {
    return Boolean(subscription.trialExpiresAt && new Date(subscription.trialExpiresAt).getTime() > now && ["trial-active", "pending-payment", "payment-failed"].includes(subscription.status));
  }
  function hasPaidAccess(now = Date.now()) {
    return Boolean(subscription.periodEndsAt && new Date(subscription.periodEndsAt).getTime() > now && ["active-subscription", "cancelled-active", "pending-payment", "payment-failed"].includes(subscription.status));
  }
  function expireIfNeeded(now = Date.now()) {
    const trialEnd = new Date(subscription.trialExpiresAt || "").getTime();
    const periodEnd = new Date(subscription.periodEndsAt || "").getTime();
    if (subscription.status === "trial-active" && Number.isFinite(trialEnd) && trialEnd <= now) {
      subscription.status = "trial-expired"; subscription.plan = "free"; subscription.expiredSource = "trial"; subscription.expiredAt = subscription.trialExpiresAt;
      return true;
    }
    if (["active-subscription", "cancelled-active"].includes(subscription.status) && Number.isFinite(periodEnd) && periodEnd <= now) {
      subscription.status = "expired-subscription"; subscription.plan = "free"; subscription.expiredSource = "subscription"; subscription.expiredAt = subscription.periodEndsAt; subscription.autoRenew = false;
      return true;
    }
    if (["payment-failed", "pending-payment"].includes(subscription.status) && subscription.trialExpiresAt && Number.isFinite(trialEnd) && trialEnd <= now && !hasPaidAccess(now)) {
      subscription.lastCheckoutStatus = "payment-failed"; subscription.status = "trial-expired"; subscription.plan = "free"; subscription.expiredSource = "trial"; subscription.expiredAt = subscription.trialExpiresAt;
      return true;
    }
    if (["payment-failed", "pending-payment"].includes(subscription.status) && Number.isFinite(periodEnd) && periodEnd <= now) {
      subscription.lastCheckoutStatus = subscription.status; subscription.status = "expired-subscription"; subscription.plan = "free"; subscription.expiredSource = "subscription"; subscription.expiredAt = subscription.periodEndsAt;
      return true;
    }
    return false;
  }
  function stateLabel() {
    return ({
      free: "Free plan", "trial-active": "Trial active · simulated", "trial-expired": "Trial expired",
      "pending-payment": "Payment pending · simulated", "active-subscription": "Active subscription · simulated",
      "payment-failed": "Payment failed · simulated", "cancelled-active": "Cancelled · access until period end",
      "expired-subscription": "Expired subscription"
    })[subscription.status] || "Free plan";
  }
  function description(now) {
    const trialDate = dateTime(subscription.trialExpiresAt);
    const periodDate = dateTime(subscription.periodEndsAt);
    if (subscription.status === "trial-active") {
      const ms = Math.max(0, new Date(subscription.trialExpiresAt).getTime() - now);
      const days = Math.floor(ms / 86400000), hours = Math.floor((ms % 86400000) / 3600000), minutes = Math.floor((ms % 3600000) / 60000);
      const remaining = window.NafasPersonalI18n?.getLanguage() === "ar" ? `${days} ${t("days")} و${hours} ${t("hours")}` : `${days} days, ${hours} hours`;
      return replaceTokens("Your 3-day AI Plus trial ends {date} ({remaining} remaining). No payment method is saved or automatic charge made.", { date: trialDate, remaining });
    }
    if (subscription.status === "trial-expired") return replaceTokens("Your trial ended {date}. You are now on Free. No payment details were collected.", { date: dateTime(subscription.expiredAt || subscription.trialExpiresAt) });
    if (subscription.status === "pending-payment") return t("Payment is pending in this demo. Premium access has not been granted.");
    if (subscription.status === "payment-failed") return t("The demo payment failed. No transaction occurred. You may retry.");
    if (subscription.status === "active-subscription") return replaceTokens("Your simulated AI Plus subscription is active until {date}. No real payment or automatic charge was processed.", { date: periodDate });
    if (subscription.status === "cancelled-active") return replaceTokens("Renewal cancelled. AI Plus access remains until {date}; no further demo renewal is scheduled.", { date: periodDate });
    if (subscription.status === "expired-subscription") return replaceTokens("Your AI Plus period ended {date}. You are now on Free.", { date: dateTime(subscription.expiredAt || subscription.periodEndsAt) });
    return t("Your plan details will appear here.");
  }
  function recordEvent(type, method) {
    const amount = type.startsWith("payment-") ? selectedPrice() : 0;
    subscription.billingHistory.push({ type, createdAt: new Date().toISOString(), ...(amount === null ? {} : { amountJod: amount }), method: method || "" });
    subscription.billingHistory = subscription.billingHistory.slice(-30);
  }
  function renderBilling() {
    const list = document.getElementById("subscription-billing-history");
    if (!list) return;
    list.replaceChildren();
    if (!subscription.billingHistory.length) { const empty = document.createElement("li"); empty.textContent = t("No demo billing events yet."); list.append(empty); return; }
    subscription.billingHistory.slice().reverse().forEach(event => {
      const row = document.createElement("li"), label = document.createElement("span"), date = document.createElement("time");
      const labels = { "trial-started": "Trial started", "payment-pending": "Simulated payment pending", "payment-failed": "Simulated payment failed", "payment-succeeded": "Simulated payment succeeded", "renewal-cancelled": "Simulated renewal cancelled", "subscription-expired": "Expired subscription" };
      label.textContent = `${t(labels[event.type] || "AI Plus")} · ${event.amountJod ? formatPrice(event.amountJod) : "—"}${event.method ? ` · ${t("Simulated payment method: ")}${t(event.method === "demo-wallet" ? "Demo wallet (no account connected)" : "Example test method (no financial details)")}` : ""}`;
      date.textContent = dateTime(event.createdAt); date.dateTime = event.createdAt;
      row.append(label, date); list.append(row);
    });
  }
  function render() {
    const now = Date.now();
    if (expireIfNeeded(now)) persist();
    const status = stateLabel(), copy = description(now);
    [dashboard, profile].filter(Boolean).forEach(root => {
      const title = root.querySelector("[data-subscription-status]"), text = root.querySelector("[data-subscription-description]");
      if (title) title.textContent = t(status);
      if (text) text.textContent = copy;
      root.dataset.subscriptionState = subscription.status;
      root.hidden = false;
    });
    const trialStart = document.getElementById("subscription-trial-start"), trialEnd = document.getElementById("subscription-trial-end"), renewal = document.getElementById("subscription-renewal-date");
    if (trialStart) trialStart.textContent = subscription.trialStartedAt ? dateTime(subscription.trialStartedAt) : "—";
    if (trialEnd) trialEnd.textContent = subscription.trialExpiresAt ? dateTime(subscription.trialExpiresAt) : "—";
    if (renewal) renewal.textContent = subscription.periodEndsAt && ["active-subscription", "cancelled-active"].includes(subscription.status) ? dateTime(subscription.periodEndsAt) : t("Not scheduled");
    const monthlyPriceNode = document.getElementById("subscription-monthly-price");
    const yearlyPriceNode = document.getElementById("subscription-yearly-price");
    const yearlyPriceRow = document.getElementById("subscription-yearly-row");
    const checkoutPriceNode = document.getElementById("checkout-monthly-price");
    const checkoutFrequency = document.getElementById("checkout-frequency");
    if (monthlyPriceNode) monthlyPriceNode.textContent = monthlyPrice ? formatPrice(monthlyPrice) : t("Not configured");
    if (yearlyPriceNode) yearlyPriceNode.textContent = yearlyPrice ? formatPrice(yearlyPrice) : t("Not configured");
    if (yearlyPriceRow) yearlyPriceRow.hidden = !yearlyPrice;
    if (frequencySelect) {
      const monthlyOption = [...frequencySelect.options].find(option => option.value === "monthly");
      const yearlyOption = [...frequencySelect.options].find(option => option.value === "yearly");
      if (monthlyOption) monthlyOption.hidden = !monthlyPrice;
      if (yearlyOption) yearlyOption.hidden = !yearlyPrice;
      if (selectedFrequency() === "yearly" && !yearlyPrice) frequencySelect.value = monthlyPrice ? "monthly" : "yearly";
      if (selectedFrequency() === "monthly" && !monthlyPrice && yearlyPrice) frequencySelect.value = "yearly";
      frequencySelect.disabled = !monthlyPrice && !yearlyPrice;
    }
    if (checkoutPriceNode) checkoutPriceNode.textContent = selectedPrice() ? formatPrice(selectedPrice()) : t("Not configured");
    if (checkoutFrequency) checkoutFrequency.textContent = t(selectedFrequency() === "yearly" ? "Yearly" : "Monthly");
    if (trialButton) {
      trialButton.hidden = subscription.trialUsed || !["free", "trial-expired", "expired-subscription"].includes(subscription.status);
      trialButton.textContent = t("Start 3-day free trial");
    }
    if (action) {
      const activePlan = ["active-subscription", "cancelled-active"].includes(subscription.status) && hasPaidAccess(now);
      action.textContent = t(activePlan ? "AI Plus access active" : ["pending-payment", "payment-failed"].includes(subscription.status) ? "Continue demo checkout" : "Explore AI Plus");
      action.dataset.action = activePlan ? "none" : "checkout";
      action.disabled = action.dataset.action === "none" || (action.dataset.action === "checkout" && !selectedPrice());
    }
    if (renewalConsent) { renewalConsent.checked = Boolean(subscription.renewalReminderConsent); renewalConsent.disabled = !["active-subscription", "cancelled-active"].includes(subscription.status) || !hasPaidAccess(now); }
    if (cancelRenewalButton) cancelRenewalButton.hidden = !subscription.renewalReminderConsent;
    if (premiumCopy) premiumCopy.textContent = hasTrialAccess(now) || hasPaidAccess(now)
      ? t("AI Plus access is active in this demo period. Advanced mood insights are a preview and are not computed from your mood data. Basic mood tracking remains available on every plan.")
      : t("Basic mood tracking remains available on every plan. AI Plus previews are optional and are not currently computed.");
    renderBilling();
  }
  function saveOrRollback(before) {
    if (persist()) return true;
    account.subscription = before; subscription = before;
    setFeedback("Your browser could not save the subscription state. No change was made."); render(); return false;
  }
  function startTrial() {
    if (subscription.trialUsed) { setFeedback("This demo account has already used its free trial."); return; }
    if (!window.confirm(t("Start 3-day free trial?"))) return;
    const before = clone(subscription), started = new Date(), expires = new Date(started.getTime() + 72 * 60 * 60 * 1000);
    subscription.status = "trial-active"; subscription.plan = "ai-plus"; subscription.trialUsed = true;
    subscription.trialStartedAt = started.toISOString(); subscription.trialExpiresAt = expires.toISOString(); subscription.simulated = true;
    recordEvent("trial-started");
    if (!saveOrRollback(before)) return;
    setFeedback("Trial started. It will expire 72 hours from this timestamp; no automatic charge will occur."); render();
  }
  function openCheckout() {
    if (!dialog) return;
    if (!selectedPrice()) { setFeedback("The selected billing frequency has no configured price. No checkout is available."); return; }
    const checkoutMessage = subscription.status === "payment-failed" ? "The demo payment failed. No transaction occurred. You may retry." : subscription.status === "pending-payment" ? "Payment is pending in this demo. Premium access has not been granted." : "Choose a demo outcome. No payment information is requested.";
    if (checkoutFeedback) checkoutFeedback.textContent = t(checkoutMessage);
    if (typeof dialog.showModal === "function") dialog.showModal(); else dialog.setAttribute("open", "");
  }
  function cancelRenewal() {
    if (subscription.status !== "active-subscription" || !subscription.periodEndsAt) return;
    if (!window.confirm(t("Cancel the simulated renewal? AI Plus access will remain until the paid demo period ends."))) return;
    const before = clone(subscription);
    subscription.status = "cancelled-active"; subscription.autoRenew = false; subscription.cancelledAt = new Date().toISOString();
    recordEvent("renewal-cancelled");
    if (!saveOrRollback(before)) return;
    setFeedback("Subscription cancelled. No future demo renewal is scheduled."); render();
  }
  function checkoutResult(result) {
    const before = clone(subscription);
    const method = document.querySelector('input[name="demo-payment-method"]:checked')?.value || "demo-wallet";
    if (result === "pending") {
      subscription.statusBeforePayment = subscription.status;
      subscription.status = "pending-payment"; subscription.checkoutStatus = "pending"; recordEvent("payment-pending", method);
      if (!saveOrRollback(before)) return;
      if (checkoutFeedback) checkoutFeedback.textContent = t("Payment is pending in this demo. Premium access has not been granted.");
      setFeedback("Payment is pending in this demo. Premium access has not been granted."); render(); return;
    }
    if (result === "failed") {
      subscription.lastCheckoutStatus = "payment-failed"; subscription.status = "payment-failed"; subscription.checkoutStatus = "failed"; recordEvent("payment-failed", method);
      if (!saveOrRollback(before)) return;
      if (checkoutFeedback) checkoutFeedback.textContent = t("The demo payment failed. No transaction occurred. You may retry.");
      setFeedback("The demo payment failed. No transaction occurred. You may retry."); render(); return;
    }
    const started = new Date(), duration = selectedFrequency() === "yearly" ? 365 : 30, ends = new Date(started.getTime() + duration * 24 * 60 * 60 * 1000);
    subscription.status = "active-subscription"; subscription.plan = "ai-plus"; subscription.periodStartedAt = started.toISOString(); subscription.periodEndsAt = ends.toISOString();
    subscription.autoRenew = false; subscription.billingFrequency = selectedFrequency(); subscription.checkoutStatus = "succeeded"; subscription.simulated = true;
    recordEvent("payment-succeeded", method);
    if (!saveOrRollback(before)) return;
    const message = replaceTokens("Simulated payment succeeded. AI Plus access is shown through {date}; no transaction occurred.", { date: dateTime(subscription.periodEndsAt) });
    if (checkoutFeedback) checkoutFeedback.textContent = message;
    if (feedback) feedback.textContent = message;
    render();
    window.setTimeout(() => { if (dialog?.open) dialog.close(); }, 1100);
  }

  if (trialButton) trialButton.addEventListener("click", startTrial);
  frequencySelect?.addEventListener("change", render);
  cancelRenewalButton?.addEventListener("click", () => {
    const before = clone(subscription); subscription.renewalReminderConsent = false; subscription.renewalConsentCancelledAt = new Date().toISOString();
    if (!saveOrRollback(before)) return;
    setFeedback("Renewal reminder cancelled. Paid access remains available until its period end."); render();
  });
  renewalConsent?.addEventListener("change", () => {
    const before = clone(subscription); subscription.renewalReminderConsent = renewalConsent.checked; subscription.renewalConsentAt = new Date().toISOString();
    if (!saveOrRollback(before)) renewalConsent.checked = Boolean(subscription.renewalReminderConsent);
    else setFeedback(renewalConsent.checked ? "Simulated renewal reminder consent saved. No automatic payment is authorized." : "Renewal reminder consent withdrawn. Current paid access remains until its end date.");
    render();
  });
  if (action) action.addEventListener("click", () => action.dataset.action === "cancel" ? cancelRenewal() : action.dataset.action === "checkout" ? openCheckout() : undefined);
  dialog?.querySelectorAll("[data-checkout-state]").forEach(button => button.addEventListener("click", () => checkoutResult(button.dataset.checkoutState)));
  window.addEventListener("nafas:languagechange", render);
  window.addEventListener("storage", event => { if (event.key === storageKey) window.location.reload(); });
  render();
  window.setInterval(render, 60000);
});
