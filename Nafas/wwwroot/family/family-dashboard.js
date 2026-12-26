"use strict";
document.documentElement.dataset.familyPage = "family-dashboard";
document.addEventListener("DOMContentLoaded", function () {
  let active;
  try { active = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (error) {}
  if (!active || active.role !== "family") return;
  const learning = window.NafasFamilyState?.read("academyProgress", []);
  const practice = window.NafasFamilyState?.read("practiceProgress", []);
  const welcome = document.getElementById("family-welcome-title");
  if (welcome && active.displayName) welcome.textContent = `Welcome, ${active.displayName}. Start with listening and care.`;
  const learningLink = document.getElementById("dashboard-academy-progress");
  if (learningLink) learningLink.textContent = `${Array.isArray(learning) ? learning.length : 0} lessons completed · Continue learning →`;
  const practiceLink = document.getElementById("dashboard-practice-progress");
  if (practiceLink) practiceLink.textContent = `${Array.isArray(practice) ? practice.length : 0} scenarios explored · Continue practice →`;
  const familyState = window.NafasFamilyState;
  const accountEmail = String(active.email || "").trim().toLowerCase();
  const invitations = familyState?.readShared("connections", []);
  const pendingInvites = (Array.isArray(invitations) ? invitations : []).filter(item => item && (item.familyEmail === accountEmail && ["pending", "accepted-awaiting-subscription"].includes(item.status) || item.origin === "personal" && item.contactEmail === accountEmail && ["pending", "accepted-awaiting-subscription"].includes(item.status)));
  const inviteList = document.getElementById("family-dashboard-invitations");
  if (inviteList) { inviteList.replaceChildren(); if (!pendingInvites.length) inviteList.append(Object.assign(document.createElement("li"), { textContent: "No pending invitations." })); else pendingInvites.slice(-5).forEach(item => { const row = document.createElement("li"); row.textContent = `${item.familyName || item.contactName || item.targetName || "Connection invitation"} · ${item.status}`; inviteList.append(row); }); }
  const consultationList = document.getElementById("family-dashboard-consultations");
  if (consultationList) { consultationList.replaceChildren(); const bookings = familyState?.readShared("consultations", []); const upcoming = (Array.isArray(bookings) ? bookings : []).filter(item => item?.familyEmail === accountEmail && item.status === "confirmed" && Date.parse(`${item.date}T${item.time}`) > Date.now()); if (!upcoming.length) consultationList.append(Object.assign(document.createElement("li"), { textContent: "No confirmed consultations." })); else upcoming.forEach(item => { const row = document.createElement("li"); row.textContent = `${item.therapistName || "Therapist"} · ${item.date} ${item.time}`; consultationList.append(row); }); }
  const count=document.getElementById("family-connected-count"),sharing=document.getElementById("family-sharing-count"),status=document.getElementById("family-summary-status");
  if(count)count.textContent="0";if(sharing)sharing.textContent="0";if(status)status.textContent="Shared summaries are not available yet";
  const dataStatus=document.getElementById("family-data-status"),empty=document.getElementById("family-dashboard-empty"),list=document.getElementById("family-dashboard-shared-updates");
  if(dataStatus)dataStatus.textContent="Shared summaries are not available yet";
  if(list){list.replaceChildren();list.hidden=true;if(empty)empty.hidden=false;}
});
