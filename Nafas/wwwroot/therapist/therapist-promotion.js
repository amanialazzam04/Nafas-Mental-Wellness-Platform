"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const panel = document.querySelector(".promotion-panel"); if (!panel) return;
  let active = null; try { active = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (_) {}
  if (!active || active.role !== "therapist") { panel.hidden = true; return; }
  const appKey = "nafas.therapistApplication.demo.v1:" + String(active.email || "demo").toLowerCase();
  let application = null; try { application = JSON.parse(sessionStorage.getItem(appKey) || "null"); } catch (_) {}
  const approved = active.email === "therapist.demo@nafas.local" || application?.status === "approved";
  if (!approved) { panel.hidden = true; return; }
  const account = String(active.email || "demo").toLowerCase();
  const consentKey = "nafas.therapistDirectoryConsent.demo.v1:" + account;
  const subscriptionKey = "nafas.therapistPromotion.demo.v1:" + account;
  const consent = document.getElementById("directory-listing-consent"), status = document.getElementById("promotion-status"), expiration = document.getElementById("promotion-expiration");
  let promotion = null, enabled = false;
  try { promotion = JSON.parse(sessionStorage.getItem(subscriptionKey) || "null"); enabled = sessionStorage.getItem(consentKey) === "true"; } catch (_) {}
  consent.checked = enabled;
  function render(message) {
    const labels = { "not-subscribed": "Not subscribed", "pending-payment": "Pending payment", "payment-failed": "Payment failed", "active-demo": "Active demo preview only", "cancelled-demo": "Cancelled demo preview" };
    status.textContent = labels[promotion?.status] || "Not subscribed";
    expiration.textContent = promotion?.status === "active-demo" ? "Sample state only. No payment, sponsored listing, or renewal is active." : promotion?.status === "cancelled-demo" ? "Cancellation preview only. No payment was processed." : "10 JOD/month proposal. No payment processing or automatic renewal is connected.";
    const feedback = document.getElementById("promotion-feedback"); if (feedback && message) feedback.textContent = message;
  }
  consent.addEventListener("change", function () {
    enabled = consent.checked;
    try { sessionStorage.setItem(consentKey, String(enabled)); } catch (_) { enabled = false; consent.checked = false; }
    render(enabled ? "Directory consent saved for this browser session only." : "Directory consent removed. No listing or sponsored placement is active.");
  });
  panel.hidden = false; render();
});
