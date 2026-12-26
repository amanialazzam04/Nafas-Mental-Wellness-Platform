"use strict";
document.addEventListener("DOMContentLoaded", function () {
  let account = null, restrictions = {}, appeals = [];
  try { account = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); restrictions = JSON.parse(localStorage.getItem("nafas.adminRestrictions.v1") || "{}"); appeals = JSON.parse(localStorage.getItem("nafas.accountAppeals.v1") || "[]"); } catch (_) {}
  const messages=new Map();
  function show(node,en,ar){if(!node)return; messages.set(node,[en,ar]); node.textContent=document.documentElement.lang==="ar"?ar:en;}
  document.addEventListener("nafas:languagechange",()=>messages.forEach((v,node)=>show(node,v[0],v[1])));
  const email = String(account?.email || "").toLowerCase(), record = restrictions[email] || {}, message = document.getElementById("account-status-message"), feedback = document.getElementById("appeal-feedback"), form = document.getElementById("appeal-form");
  if (!account || !email) { location.replace("/Account/Login"); return; }
  if(record.status==="banned") show(message,"This account is currently restricted. An appeal is available below.","هذا الحساب مقيّد حاليًا. يمكنك تقديم اعتراض أدناه.");
  else { const until=record.suspendedUntil; show(message,until?`This account is temporarily suspended until ${until}.`:"This account is temporarily suspended until further notice.",until?`الحساب موقوف مؤقتًا حتى ${until}.`:"الحساب موقوف مؤقتًا حتى إشعار آخر."); }
  form.addEventListener("submit", event => { event.preventDefault(); const text = document.getElementById("appeal-message").value.trim(); if (!text) return; if (!Array.isArray(appeals)) appeals = []; if (appeals.some(row => row.email === email && row.status === "pending")) { show(feedback,"You already have a pending appeal.","لديك اعتراض قيد المراجعة بالفعل."); return; } appeals.push({ id: `appeal-${Date.now().toString(36)}`, email, role: account.role, message: text, status: "pending", createdAt: new Date().toISOString() }); try { localStorage.setItem("nafas.accountAppeals.v1", JSON.stringify(appeals)); form.reset(); show(feedback,"Appeal saved for the Support Team in this browser demo.","حُفظ الاعتراض لفريق الدعم في هذا العرض التجريبي للمتصفح."); } catch (_) { show(feedback,"The appeal could not be saved in this browser.","تعذر حفظ الاعتراض في هذا المتصفح."); } });
  document.getElementById("status-logout").addEventListener("click", () => { sessionStorage.removeItem("nafas.activeDemoAccount.v1"); location.replace("/Account/Login"); });
});
