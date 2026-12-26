"use strict";
(function () {
  let active;
  try { active = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (error) {}
  if (!active || active.role !== "therapist") { location.replace("/Account/Login"); return; }
  try { const restriction = JSON.parse(localStorage.getItem("nafas.adminRestrictions.v1") || "{}")[String(active.email || "").toLowerCase()], activeSuspension = restriction?.status === "suspended" && Date.parse(`${restriction.suspendedUntil || "9999-12-31"}T23:59:59`) > Date.now(); if (restriction?.status === "banned" || activeSuspension) { location.replace("/Shared/AccountStatus"); return; } } catch (_) {}
  document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll(".logout-link").forEach(link => link.addEventListener("click", () => sessionStorage.removeItem("nafas.activeDemoAccount.v1")));
  });
  const currentPath = location.pathname.toLowerCase().replace(/\/+$/, "");
  if (active.email === "therapist.demo@nafas.local" || currentPath.endsWith("therapist-application.html") || currentPath === "/therapist/application") return;
  let application = null;
  try { const accounts = JSON.parse(localStorage.getItem("nafas.frontendDemoAccounts.v1") || "{}"); application = accounts[String(active.email || "").toLowerCase()]?.therapistApplication || null; } catch (error) {}
  if (!application || application.status !== "approved") location.replace("/Therapist/Application");
})();
