"use strict";
document.addEventListener("DOMContentLoaded", function () {
  let account; try { account = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (_) { return; }
  if (!account?.email || !["user", "family", "therapist"].includes(account.role)) return;
  const email = String(account.email).toLowerCase(), key = `nafas.adminUserNotices.v1:${email}`, host = document.querySelector("main, .main-content, .portal-container"), arabic = document.documentElement.lang?.toLowerCase().startsWith("ar") || document.documentElement.dir === "rtl"; if (!host) return;
  function render() {
    let rows = []; try { const value = JSON.parse(localStorage.getItem(key) || "[]"); rows = Array.isArray(value) ? value : []; } catch (_) {}
    const current = rows.filter(row => !row.readAt); host.querySelector(".admin-user-notices")?.remove(); if (!current.length) return;
    const panel = document.createElement("section"); panel.className = "admin-user-notices"; panel.setAttribute("aria-label", "Account notices"); panel.setAttribute("role", "status"); panel.style.cssText = "margin:1rem auto;padding:1rem;border:1px solid #c9dbe6;border-radius:12px;background:#f5fbff;max-width:1100px";
    const heading = document.createElement("h2"); heading.textContent = arabic ? "تحديثات الحساب" : "Account updates"; panel.append(heading);
    current.forEach(notice => { const row = document.createElement("article"), copy = document.createElement("p"), action = document.createElement("button"); row.style.cssText = "display:flex;align-items:center;justify-content:space-between;gap:1rem"; copy.textContent = notice.type === "account-status" ? (arabic ? `تحديث إداري لحالة الحساب: ${notice.status}. السبب: ${notice.reason}${notice.until ? ` · حتى ${notice.until}` : ""}` : `Admin account status update: ${notice.status}. Reason: ${notice.reason}${notice.until ? ` · Until ${notice.until}` : ""}`) : (arabic ? `تحديث إداري: ${notice.message || notice.reason || "يرجى مراجعة حسابك."}` : `Admin update: ${notice.message || notice.reason || "Please review your account."}`); action.type = "button"; action.className = "secondary-button"; action.textContent = arabic ? "تحديد كمقروء" : "Mark as read"; action.addEventListener("click", () => { const latest = (() => { try { return JSON.parse(localStorage.getItem(key) || "[]"); } catch (_) { return []; } })(); const item = latest.find(value => value.id === notice.id); if (item && !item.readAt) { item.readAt = new Date().toISOString(); localStorage.setItem(key, JSON.stringify(latest)); render(); } }); row.append(copy, action); panel.append(row); });
    host.prepend(panel);
  }
  render(); window.addEventListener("storage", event => { if (event.key === key) render(); });
});
