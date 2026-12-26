"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const form = document.getElementById("therapist-application-form"), feedback = document.getElementById("application-feedback"), activeKey = "nafas.activeDemoAccount.v1", accountsKey = "nafas.frontendDemoAccounts.v1";
  let active; try { active = JSON.parse(sessionStorage.getItem(activeKey) || "null"); } catch (_) {}
  document.querySelectorAll('a[href="../loginpage/login.html"], a[href="/Account/Login"]').forEach(link => link.addEventListener("click", () => sessionStorage.removeItem(activeKey)));
  if (!form || !feedback || active?.role !== "therapist") { if (feedback) feedback.textContent = "Sign in with a therapist demo account to submit an application."; if (form) form.querySelectorAll("button").forEach(button => button.disabled = true); return; }
  const email = String(active.email || "").trim().toLowerCase(), fields = [...form.querySelectorAll("[name]")], field = name => form.elements.namedItem(name);
  if (email === "therapist.demo@nafas.local") { feedback.textContent = "Approved demo profile. This is a fictional interface state; no professional credentials were verified."; form.hidden = true; return; }
  function readAccounts() { try { const value = JSON.parse(localStorage.getItem(accountsKey) || "{}"); return value && typeof value === "object" && !Array.isArray(value) ? value : {}; } catch (_) { return {}; } }
  function currentApplication() { const account = readAccounts()[email]; return account?.role === "therapist" ? account.therapistApplication || { status: "draft" } : null; }
  function saveApplication(status, details) {
    const accounts = readAccounts(), account = accounts[email];
    if (!account || account.role !== "therapist") { feedback.textContent = "Therapist account could not be found in this browser."; return false; }
    account.therapistApplication = { ...(account.therapistApplication || {}), status, details, submittedAt: ["pending-review"].includes(status) ? new Date().toISOString() : account.therapistApplication?.submittedAt || null, updatedAt: new Date().toISOString(), reason: "", note: "" };
    try { localStorage.setItem(accountsKey, JSON.stringify(accounts)); sessionStorage.setItem("nafas.therapistApplication.demo.v1:" + email, JSON.stringify(account.therapistApplication)); return true; }
    catch (_) { feedback.textContent = "Browser storage is unavailable; the application was not saved."; return false; }
  }
  function readDetails() { const values = {}; fields.forEach(input => { if (input.type === "checkbox") values[input.name] = input.checked; else if (input.type !== "file") values[input.name] = input.value.trim(); }); return values; }
  function fillDetails(details = {}) { fields.forEach(input => { if (!(input.name in details)) return; if (input.type === "checkbox") input.checked = Boolean(details[input.name]); else if (input.type !== "file") input.value = details[input.name] || ""; }); }
  function showStatus() {
    const application = currentApplication(); if (!application) return;
    field("email").value = email;
    fillDetails(application.details);
    const labels = { draft: "Draft", "pending-review": "Pending Review", "under-review": "Pending Review", "needs-changes": "Needs Changes", approved: "Approved", rejected: "Rejected" };
    feedback.textContent = "Application status: " + (labels[application.status] || "Draft") + (application.reason || application.note ? " · Admin note: " + (application.reason || application.note) : "") + ". Use fictional values only; no documents are uploaded or verified.";
    form.hidden = ["pending-review", "under-review", "approved", "rejected"].includes(application.status);
  }
  showStatus();
  document.getElementById("save-application-draft").addEventListener("click", function () {
    if (saveApplication("draft", readDetails())) { feedback.textContent = "Draft saved for this browser demo. Use fictional values only; nothing was uploaded."; form.hidden = false; }
  });
  form.addEventListener("submit", function (event) {
    event.preventDefault(); if (!form.reportValidity()) return;
    const prior = currentApplication(); if (["approved", "rejected"].includes(prior?.status)) return;
    if (!saveApplication("pending-review", readDetails())) return;
    form.hidden = true; feedback.textContent = "Application submitted for Admin review. This is a local demo record; credentials are not verified and no files are requested or uploaded.";
  });
});
