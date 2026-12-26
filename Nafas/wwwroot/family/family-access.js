"use strict";
(function () {
  let active;
  try { active = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (error) {}
  if (!active || active.role !== "family") { location.replace("/Account/Login"); return; }
  try { const restriction = JSON.parse(localStorage.getItem("nafas.adminRestrictions.v1") || "{}")[String(active.email || "").toLowerCase()], activeSuspension = restriction?.status === "suspended" && Date.parse(`${restriction.suspendedUntil || "9999-12-31"}T23:59:59`) > Date.now(); if (restriction?.status === "banned" || activeSuspension) { location.replace("/Shared/AccountStatus"); return; } } catch (_) {}
})();
