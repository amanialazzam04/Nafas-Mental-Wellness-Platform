"use strict";
(() => {
  function simulatePurchase(current, plan, amountJod, timestamp) {
    if (!['monthly', 'yearly'].includes(plan) || !Number.isFinite(Number(amountJod)) || Number(amountJod) <= 0) return null;
    const now = Number.isFinite(timestamp) ? timestamp : Date.now();
    const oldEnd = Date.parse(current?.expiresAt || current?.periodEndsAt || '');
    const base = current && ['active', 'cancelled-active'].includes(current.status) && Number.isFinite(oldEnd) && oldEnd > now ? oldEnd : now;
    const days = plan === 'yearly' ? 365 : 30;
    return { status: 'active', plan, startedAt: current?.startedAt || new Date(now).toISOString(), expiresAt: new Date(base + days * 86400000).toISOString(), autoRenew: Boolean(current?.autoRenew), renewalConsentAt: current?.renewalConsentAt || null, simulated: true, lastPaymentAmountJod: Number(amountJod) };
  }
  function isExpired(subscription, now) {
    const end = Date.parse(subscription?.expiresAt || subscription?.periodEndsAt || '');
    return !Number.isFinite(end) || end <= (Number.isFinite(now) ? now : Date.now());
  }
  function configuredPrice(config, frequency) {
    const source = config && typeof config === "object" ? config : {};
    const value = Number(source[frequency === "yearly" ? "yearlyPriceJod" : "monthlyPriceJod"]);
    const approved = source.status ? source.status === "approved" : source.demo === true;
    return Number.isFinite(value) && value > 0 && approved ? value : null;
  }
  function refundPercent(hoursUntilStart, policy = {}) {
    const hours = Number(hoursUntilStart);
    if (!Number.isFinite(hours)) return 0;
    if (hours >= 24) return Number(policy.before24Hours) || 0;
    if (hours > 0) return Number(policy.under24Hours) || 0;
    return Number(policy.afterStart) || 0;
  }
  function renewIfDue(subscription, amountJod, timestamp) {
    const now = Number.isFinite(timestamp) ? timestamp : Date.now();
    if (!subscription?.autoRenew || !['active', 'cancelled-active'].includes(subscription.status) || !isExpired(subscription, now) || !Number.isFinite(Number(amountJod)) || Number(amountJod) <= 0) return null;
    const renewed = simulatePurchase({ ...subscription, status: 'expired' }, subscription.plan, Number(amountJod), now);
    if (!renewed) return null;
    renewed.autoRenew = true; renewed.renewalConsentAt = subscription.renewalConsentAt || null; renewed.lastRenewalAt = new Date(now).toISOString();
    return { subscription: renewed, transaction: { id: `auto-renew-${now.toString(36)}`, type: 'subscription-auto-renewal', plan: renewed.plan, amountJod: Number(amountJod), status: 'simulated-succeeded', createdAt: new Date(now).toISOString(), demo: true } };
  }
  function submitReview(consultation, reviews, rating, comment, timestamp) {
    const score=Number(rating),body=String(comment||"").trim(),prior=Array.isArray(reviews)?reviews:[];
    if(!consultation||consultation.status!=="completed"||consultation.paymentStatus!=="simulated-succeeded"||!consultation.id||!consultation.familyEmail||!consultation.therapistEmail||!Number.isInteger(score)||score<1||score>5||body.length>500||prior.some(item=>item?.consultationId===consultation.id&&item?.familyEmail===consultation.familyEmail))return null;
    return{id:`review-${consultation.id}`,consultationId:consultation.id,familyEmail:consultation.familyEmail,therapistEmail:consultation.therapistEmail,therapistName:consultation.therapistName||"Therapist",rating:score,comment:body,createdAt:timestamp||new Date().toISOString(),status:"visible",demo:true};
  }
  window.NafasFamilyLifecycle = { simulatePurchase, isExpired, refundPercent, renewIfDue, submitReview, configuredPrice };
})();
