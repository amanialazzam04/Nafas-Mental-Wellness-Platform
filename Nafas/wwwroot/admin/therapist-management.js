"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const root = document.getElementById("therapist-application-queue");
  const promotionRoot = document.getElementById("therapist-promotion-queue");
  const priceRoot = document.getElementById("therapist-price-queue");
  const groupRoot = document.getElementById("therapist-group-queue");
  const payoutRoot = document.getElementById("therapist-payout-queue");
  const profileChangeRoot = document.getElementById("therapist-profile-change-queue");
  const therapistControls = document.getElementById("therapist-account-controls");
  const commissionInput = document.getElementById("therapist-commission-rate");
  try { const config=JSON.parse(localStorage.getItem("nafas.therapistCommissionConfig.v1")||"null");if(config&&Number.isFinite(Number(config.percent)))commissionInput.value=config.percent; } catch (_) {}
  document.getElementById("save-therapist-commission")?.addEventListener("click",()=>{const value=Number(commissionInput.value);if(!commissionInput.value||!Number.isFinite(value)||value<0||value>100){document.getElementById("commission-feedback").textContent="Enter a commission rate between 0 and 100.";return;}localStorage.setItem("nafas.therapistCommissionConfig.v1",JSON.stringify({percent:value,updatedAt:new Date().toISOString(),admin:active?.email}));document.getElementById("commission-feedback").textContent="Commission setting saved in this browser.";});
  const key = "nafas.frontendDemoAccounts.v1";
  const activeKey = "nafas.activeDemoAccount.v1";
  let active;
  try { active = JSON.parse(sessionStorage.getItem(activeKey) || "null"); } catch (error) {}
  const adminState = window.NafasAdminState;
  if (!active || active.role !== "admin") {
    root.textContent = "Admin demo sign-in is required to review applications.";
    return;
  }
  function readAccounts() { try { return JSON.parse(localStorage.getItem(key) || "{}"); } catch (error) { return {}; } }
  function renderTherapistControls() {
    if (!therapistControls || !adminState?.can("therapists.manage")) return;
    therapistControls.replaceChildren();
    Object.entries(readAccounts()).filter(([, account]) => account.role === "therapist").forEach(([email, account]) => {
      const current = adminState.restrictionRows()[email.toLowerCase()] || { status: "active", history: [] };
      const card = document.createElement("article"), title = document.createElement("h3"), detail = document.createElement("p"), actions = document.createElement("div");
      card.className = "admin-record-card"; title.textContent = account.therapistApplication?.details?.name || account.name || email; detail.textContent = `${email} · ${current.status}${current.suspendedUntil ? ` until ${current.suspendedUntil}` : ""}`; actions.className = "form-actions"; card.append(title, detail);
      const addAction = action => { const button = document.createElement("button"); button.type = "button"; button.className = "secondary-button"; button.textContent = action === "suspend" ? "Suspend therapist" : action === "ban" ? "Ban therapist" : "Reactivate therapist"; button.addEventListener("click", () => {
        const reason = window.prompt(action === "reactivate" ? "Reason for reactivation (required)" : `Reason to ${action} this therapist (required)`); if (!String(reason || "").trim()) return;
        const until = action === "suspend" ? window.prompt("Suspension end date (YYYY-MM-DD)") : ""; if (action === "suspend" && (!until || Date.parse(`${until}T23:59:59`) <= Date.now())) return;
        if (!window.confirm(`${button.textContent}: ${email}?`)) return;
        const latest = adminState.restrictionRows(), before = latest[email.toLowerCase()] || { status: "active", history: [] }, next = adminState.transitionRestriction(before, action, { reason, until }, new Date().toISOString(), active.email);
        if (!next || !adminState.saveRestriction(email, next)) return;
        adminState.recordAudit({ action: `therapist.account.${action}`, targetId: email, reason, previousStatus: before.status || "active", newStatus: next.status }); renderTherapistControls();
      }); actions.append(button); };
      if (current.status === "active") { addAction("suspend"); addAction("ban"); } else addAction("reactivate"); card.append(actions);
      if (current.history?.length) { const last = current.history.at(-1), history = document.createElement("p"); history.textContent = `Last action: ${last.action} · ${last.timestamp} · ${last.reason}`; card.append(history); }
      therapistControls.append(card);
    });
    if (!therapistControls.children.length) therapistControls.textContent = "No registered therapist accounts.";
  }
  function saveStatus(email, status, note) {
    if (!adminState?.can("therapists.manage")) return;
    if (["rejected", "more-info"].includes(status) && !String(note || "").trim()) return;
    const accounts = readAccounts();
    const account = accounts[email];
    if (!account) return;
    const previousStatus = account.therapistApplication?.status || "pending";
    const nextStatus = status === "more-info" ? "needs-changes" : status;
    account.therapistApplication = { ...(account.therapistApplication || {}), status: nextStatus, note: note || "", reason: note || "", reviewedAt: new Date().toISOString() };
    accounts[email] = account;
    localStorage.setItem(key, JSON.stringify(accounts));
    adminState.recordAudit({ action: `therapist.application.${nextStatus}`, targetId: email, reason: note || "Application approved", previousStatus, newStatus: nextStatus });
    try { const notificationKey = "nafas.therapistNotifications.v1:" + String(email).toLowerCase(), list = JSON.parse(localStorage.getItem(notificationKey) || "[]"); const notifications = Array.isArray(list) ? list : []; notifications.push({ id: "tn-" + Date.now().toString(36), type: "application-decision", status: nextStatus, message: note || (nextStatus === "approved" ? "Your demo application was approved." : nextStatus === "rejected" ? "Your demo application was rejected." : "Changes were requested for your demo application."), createdAt: new Date().toISOString(), read: false }); localStorage.setItem(notificationKey, JSON.stringify(notifications.slice(-100))); } catch (_) {}
    render();
  }
  function renderPromotions() {
    if (!promotionRoot) return;
    promotionRoot.replaceChildren();
    const accounts = readAccounts();
    const eligible = Object.entries(accounts).filter(([, account]) =>
      account.role === "therapist" && account.therapistApplication?.status === "approved" && account.therapistDirectoryListing?.enabled === true && account.therapistPromotion && ["pending-review", "active"].includes(account.therapistPromotion.status)
    );
    if (!eligible.length) {
      const empty = document.createElement("p"); empty.className = "empty-state"; empty.textContent = "No eligible Sponsored promotion requests. A therapist must be approved and opt in to directory listing first."; promotionRoot.append(empty); return;
    }
    eligible.forEach(([email, account]) => {
      const promotion = account.therapistPromotion;
      if (promotion.status === "active" && promotion.expiresAt && new Date(promotion.expiresAt).getTime() <= Date.now()) {
        promotion.status = "expired"; promotion.updatedAt = new Date().toISOString();
        localStorage.setItem(key, JSON.stringify(accounts));
      }
      if (promotion.status === "expired") return;
      const card = document.createElement("article"); card.className = "promotion-admin-row";
      const heading = document.createElement("h3"); heading.textContent = account.therapistApplication.details?.name || account.name || email; heading.dataset.i18nIgnore = "";
      const status = document.createElement("p"); status.textContent = `Promotion status: ${promotion.status === "active" ? "Sponsored · active" : "Pending Admin promotion review"}`;
      const date = document.createElement("p"); date.textContent = promotion.expiresAt ? `Expires: ${new Date(promotion.expiresAt).toLocaleString(window.NafasAdminI18n?.getLocale()||undefined)}` : "Monthly placement: 30 days from simulated activation";
      const note = document.createElement("p"); note.textContent = "Paid placement is a visibility option only. It does not change professional approval or qualifications.";
      card.append(heading, status, date, note);
      const actions = document.createElement("div"); actions.className = "admin-toolbar";
      const button = document.createElement("button"); button.type = "button";
      if (promotion.status === "pending-review") {
        button.className = "primary-button"; button.textContent = "Activate 30-day Sponsored placement · simulated";
        button.addEventListener("click", function () {
          const latest = readAccounts(), current = latest[email];
          if (!current || current.role !== "therapist" || current.therapistApplication?.status !== "approved" || current.therapistDirectoryListing?.enabled !== true || current.therapistPromotion?.status !== "pending-review") return;
          const startsAt = new Date();
          current.therapistPromotion = { ...current.therapistPromotion, status: "active", startsAt: startsAt.toISOString(), expiresAt: new Date(startsAt.getTime() + 30 * 24 * 60 * 60 * 1000).toISOString(), label: "Sponsored", simulated: true, paymentStatus: "not-processed", updatedAt: startsAt.toISOString() };
          localStorage.setItem(key, JSON.stringify(latest)); renderPromotions();
        });
      } else {
        button.className = "secondary-button"; button.textContent = "End Sponsored placement";
        button.addEventListener("click", function () {
          const latest = readAccounts(), current = latest[email];
          if (!current || current.therapistApplication?.status !== "approved" || current.therapistPromotion?.status !== "active") return;
          current.therapistPromotion.status = "expired"; current.therapistPromotion.updatedAt = new Date().toISOString();
          localStorage.setItem(key, JSON.stringify(latest)); renderPromotions();
        });
      }
      actions.append(button); card.append(actions); promotionRoot.append(card);
    });
  }
  function renderPrices() {
    if (!priceRoot) return; priceRoot.replaceChildren();
    const entries = Object.entries(readAccounts()).filter(([, account]) => account.role === "therapist" && account.therapistApplication?.status === "approved");
    if (!entries.length) { priceRoot.textContent = "Approve a therapist application before reviewing prices."; return; }
    entries.forEach(([email, account]) => { const card=document.createElement("article"),title=document.createElement("h3"),copy=document.createElement("p"); title.textContent=account.therapistApplication.details?.name||account.name||email; copy.textContent=window.NafasAdminI18n?.t("Family consultation approved price: {price}. Therapists submit proposed prices from their profile for review.",{price:account.therapistConsultationPriceApproval?.status==="approved"?`${Number(account.therapistConsultationPriceApproval.amountJod).toFixed(2)} JOD`:"not configured"})||`Family consultation approved price: ${account.therapistConsultationPriceApproval?.status==="approved"?`${Number(account.therapistConsultationPriceApproval.amountJod).toFixed(2)} JOD`:"not configured"}. Therapists submit proposed prices from their profile for review.`; card.append(title,copy); priceRoot.append(card); });
  }  function renderGroups(){if(!groupRoot)return;let rows=[];try{rows=JSON.parse(localStorage.getItem("nafas.publishedGroupSessions.v1")||"[]");}catch(_){}groupRoot.replaceChildren();rows.filter(row=>row&&(row.status==="pending-review"||row.priceApproval==="pending"||row.publicationApproval==="pending")).forEach(row=>{const card=document.createElement("article"),title=document.createElement("h3"),copy=document.createElement("p");title.textContent=row.title;copy.textContent=`${row.therapistName} · ${row.startsAt} · ${row.capacity} seats · approved ${row.approvedPriceJod??"none"} JOD · proposed ${row.pendingPriceJod??row.priceJod} JOD`;card.append(title,copy);if(row.publicationApproval!=="approved"){const publish=document.createElement("button");publish.type="button";publish.className="secondary-button";publish.textContent="Approve publication";publish.addEventListener("click",()=>{const latest=JSON.parse(localStorage.getItem("nafas.publishedGroupSessions.v1")||"[]"),target=latest.find(item=>item.id===row.id);if(!target)return;target.publicationApproval="approved";target.publicationReviewedAt=new Date().toISOString();if(target.priceApproval==="approved"){target.status="published";target.adminApproved=true;}localStorage.setItem("nafas.publishedGroupSessions.v1",JSON.stringify(latest));renderGroups();});card.append(publish);}if(row.priceApproval==="pending"){[["approve","Approve proposed price"],["request-changes","Request price correction"],["reject","Reject proposed price"]].forEach(([action,label])=>{const button=document.createElement("button");button.type="button";button.className=action==="approve"?"primary-button":"secondary-button";button.textContent=label;button.addEventListener("click",()=>{const reason=action==="approve"?"":window.prompt(window.NafasAdminI18n?.t(action==="reject"?"Reason for price rejection (required)":"Price correction required (required)")||(action==="reject"?"Reason for price rejection (required)":"Price correction required (required)"));if(action!=="approve"&&!String(reason||"").trim())return;const latest=JSON.parse(localStorage.getItem("nafas.publishedGroupSessions.v1")||"[]"),index=latest.findIndex(item=>item.id===row.id);if(index<0)return;const config=(()=>{try{return JSON.parse(localStorage.getItem("nafas.therapistCommissionConfig.v1")||"null");}catch(_){return null;}})(),next=window.NafasTherapistState?.transitionGroupPrice(latest[index],action,reason||"",config);if(!next)return;latest[index]=next;if(next.publicationApproval==="approved"&&next.priceApproval==="approved"){next.status="published";next.adminApproved=true;}localStorage.setItem("nafas.publishedGroupSessions.v1",JSON.stringify(latest));renderGroups();});card.append(button);});}groupRoot.append(card);});if(!groupRoot.children.length)groupRoot.textContent="No group publications or prices awaiting review.";}  function renderPayouts(){if(!payoutRoot)return;let rows=[];try{rows=JSON.parse(localStorage.getItem("nafas.therapistPayouts.v1")||"[]");}catch(_){}payoutRoot.replaceChildren();rows.forEach(row=>{const card=document.createElement("article"),title=document.createElement("h3"),copy=document.createElement("p");title.textContent=row.therapistEmail;copy.textContent=`${Number(row.amountJod).toFixed(2)} JOD · ${row.month||""} · ${row.status} · simulated`;card.append(title,copy);const next={pending:"eligible",eligible:"processing",processing:"paid"}[row.status];if(next){const button=document.createElement("button");button.type="button";button.className="secondary-button";button.textContent=`Mark ${next}`;button.addEventListener("click",()=>{let latest=[];try{latest=JSON.parse(localStorage.getItem("nafas.therapistPayouts.v1")||"[]");}catch(_){}const target=latest.find(item=>item.id===row.id);if(!target||target.status!==row.status)return;target.status=next;target.updatedAt=new Date().toISOString();localStorage.setItem("nafas.therapistPayouts.v1",JSON.stringify(latest));renderPayouts();});card.append(button);}payoutRoot.append(card);});if(!payoutRoot.children.length)payoutRoot.textContent="No payout requests.";}
  function renderProfileChanges(){if(!profileChangeRoot)return;let rows=[];try{rows=JSON.parse(localStorage.getItem("nafas.therapistProfileChangeRequests.v1")||"[]");}catch(_){}profileChangeRoot.replaceChildren();rows.filter(row=>row.status==="pending").forEach(row=>{const card=document.createElement("article"),title=document.createElement("h3"),details=document.createElement("pre");title.textContent=row.therapistEmail;details.textContent=JSON.stringify(row.changes,null,2);card.append(title,details);[["approve","Approve changes"],["request-changes","Request corrections"],["reject","Reject request"]].forEach(([action,label])=>{const button=document.createElement("button");button.type="button";button.className=action==="approve"?"primary-button":"secondary-button";button.textContent=label;button.addEventListener("click",()=>{let latest=[];try{latest=JSON.parse(localStorage.getItem("nafas.therapistProfileChangeRequests.v1")||"[]");}catch(_){}const request=latest.find(item=>item.id===row.id&&item.status==="pending"),reason=action==="approve"?"":window.prompt(window.NafasAdminI18n?.t(action==="reject"?"Reason for rejection (required)":"Corrections required (required)")||(action==="reject"?"Reason for rejection (required)":"Corrections required (required)"));if(!request||action!=="approve"&&!String(reason||"").trim())return;const next=window.NafasTherapistState?.transitionProfileChange(request,action,reason||"");if(!next)return;Object.assign(request,next);if(action==="approve"){const accounts=readAccounts(),account=accounts[String(row.therapistEmail).toLowerCase()];if(!account)return;const updated=window.NafasTherapistState?.applyApprovedProfessionalChanges(account,next);if(!updated)return;accounts[String(row.therapistEmail).toLowerCase()]=updated;localStorage.setItem(key,JSON.stringify(accounts));}localStorage.setItem("nafas.therapistProfileChangeRequests.v1",JSON.stringify(latest));renderProfileChanges();renderPrices();});card.append(button);});profileChangeRoot.append(card);});if(!profileChangeRoot.children.length)profileChangeRoot.textContent="No professional profile changes awaiting review.";}  function render() {
    root.replaceChildren();
    const pending = Object.entries(readAccounts()).filter(([, account]) => account.role === "therapist" && account.therapistApplication && account.therapistApplication.status !== "not-submitted");
    if (!pending.length) {
      const empty = document.createElement("div"); empty.className = "empty-state";
      const title = document.createElement("h3"); title.textContent = "No therapist applications yet";
      const copy = document.createElement("p"); copy.textContent = "Therapist demo applicants will appear here after submitting their professional details.";
      empty.append(title, copy); root.append(empty); renderPromotions(); renderPrices();renderGroups();renderPayouts();renderProfileChanges();renderTherapistControls(); return;
    }
    pending.forEach(([email, account]) => {
      const application = account.therapistApplication;
      const card = document.createElement("article"); card.className = "panel";
      const title = document.createElement("h3"); title.textContent = account.name || application.details?.name || email;
      const status = document.createElement("p"); status.textContent = `Status: ${application.status || "not submitted"}`;
      const details = document.createElement("dl");
      const entries = application.details ? Object.entries(application.details) : [];
      entries.forEach(([label, value]) => { const dt = document.createElement("dt"); dt.textContent = label.replace(/[A-Z]/g, c => ` ${c.toLowerCase()}`); const dd = document.createElement("dd"); dd.textContent = String(value || ""); dd.dataset.i18nIgnore = ""; details.append(dt, dd); });
      const note = document.createElement("p"); note.textContent = application.note ? `Admin note: ${application.note}` : "";
      card.append(title, status, details, note);
      const actions = document.createElement("div"); actions.className = "admin-toolbar";
      const action = (label, state, primary) => { const button = document.createElement("button"); button.type = "button"; button.className = primary ? "primary-button" : "secondary-button"; button.textContent = label; button.addEventListener("click", () => { let reason = ""; if (state === "more-info" || state === "rejected") reason = window.prompt(window.NafasAdminI18n?.t(state === "rejected" ? "Optional reason for rejection:" : "What information is needed?") || (state === "rejected" ? "Optional reason for rejection:" : "What information is needed?")) || ""; saveStatus(email, state, reason); }); actions.append(button); };
      if (application.status === "pending-review" || application.status === "under-review" || application.status === "pending") { action("Approve", "approved", true); action("Reject", "rejected", false); action("Request changes", "more-info", false); }
      card.append(actions); root.append(card);
    });
    renderPromotions(); renderPrices();renderGroups();renderPayouts();renderProfileChanges();renderTherapistControls();
  }
  render();
  window.addEventListener("nafas:admin-languagechange", render);
});
