"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const form = document.getElementById("therapist-profile-form"), feedback = document.getElementById("profile-feedback");
  const key = "nafas.frontendDemoAccounts.v1", activeKey = "nafas.activeDemoAccount.v1", queueKey = "nafas.therapistProfileChangeRequests.v1";
  let active = null, accounts = {}; try { active = JSON.parse(sessionStorage.getItem(activeKey) || "null"); accounts = JSON.parse(localStorage.getItem(key) || "{}"); } catch (_) {}
  const email = String(active?.email || "").trim().toLowerCase(), account = accounts[email]; if (!form || !account) return;
  const details = account?.therapistApplication?.details || {}, saved = account?.therapistProfile || {};
  const status = document.getElementById("credential-verification-status"), verificationCopy = document.getElementById("verification-copy");
  if (status) status.textContent = active?.demo ? "Approved demo state · fictional" : account.therapistApplication?.status || "Pending review";
  if (verificationCopy) verificationCopy.textContent = "Approval status is read-only. Credential and price changes require Admin review; previously approved public information remains active until approval.";
  const map = { displayName: saved.displayName || details.name || account.name, email, specialization: details.specialty, qualifications: details.qualifications, certificates: details.certificates, licenseNumber: details.licenseNumber, licenseDocumentName: details.licenseDocumentName, education: details.education, experience: details.experience, languages: details.languages, formats: details.formats, duration: details.durationMinutes, priceJod: account.therapistIndividualPriceApproval?.amountJod, familyConsultationPriceJod: account.therapistConsultationPriceApproval?.amountJod, contact: saved.contact };
  Object.entries(map).forEach(([name, value]) => { const field = form.elements.namedItem(name); if (field && value !== undefined && value !== null) field.value = String(value); });
  const savedWorkingHours = saved.workingHours || {}; if (form.elements.namedItem("workingStart")) form.elements.namedItem("workingStart").value = savedWorkingHours.start || ""; if (form.elements.namedItem("workingEnd")) form.elements.namedItem("workingEnd").value = savedWorkingHours.end || "";
  const unavailableField = form.elements.namedItem("unavailableDates"); if (unavailableField) unavailableField.value = (Array.isArray(saved.unavailableDates) ? saved.unavailableDates : []).join("\n");
  const workingDays = Array.isArray(saved.workingDays) ? saved.workingDays : []; form.querySelectorAll('[name="workingDays"]').forEach(field => field.checked = workingDays.includes(field.value));
  let changeQueue = []; try { changeQueue = JSON.parse(localStorage.getItem(queueKey) || "[]"); } catch (_) {}
  const requestedChanges = (Array.isArray(changeQueue) ? changeQueue : []).filter(row => row.therapistEmail === email && ["needs-changes", "rejected"].includes(row.status)).at(-1);
  function renderChangeStatus() { const box = document.getElementById("professional-change-status"); if (!box) return; box.replaceChildren(); const own = changeQueue.filter(row => String(row.therapistEmail || "").toLowerCase() === email && !["resubmitted"].includes(row.status)); if (!own.length) { box.textContent = "No professional or price changes are awaiting review."; return; } own.slice().reverse().forEach(row => { const item = document.createElement("article"), heading = document.createElement("h3"), body = document.createElement("p"); heading.textContent = `${window.TherapistI18n?.t(row.kind === "group-price" ? "Group price" : "Professional change") || (row.kind === "group-price" ? "Group price" : "Professional change")} · ${window.TherapistI18n?.t(row.status) || row.status}`; body.textContent = Object.entries(row.changes || {}).map(([field,value]) => `${field}: ${value}`).join(" · ") + (row.reason ? ` · Admin reason: ${row.reason}` : ""); item.append(heading, body); box.append(item); }); }
  if (requestedChanges) {
    const names = { specialty: "specialization", priceJod: "priceJod", familyConsultationPriceJod: "familyConsultationPriceJod" };
    Object.entries(requestedChanges.changes || {}).forEach(([name, value]) => { const field = form.elements.namedItem(names[name] || name); if (field && value !== undefined && value !== null) field.value = String(value); });
    if (feedback) feedback.textContent = `Admin requested changes: ${requestedChanges.reason || "Please review and resubmit your professional information."}`;
  }
  const photo = document.getElementById("profile-photo"); photo?.addEventListener("change", () => { const label = document.getElementById("profile-photo-name"); if (label) label.textContent = photo.files[0] ? photo.files[0].name + " · filename only, not uploaded" : "No image is uploaded or stored."; });
  function renderReviews() {
    const root = document.getElementById("therapist-own-reviews"); if (!root) return; root.replaceChildren();
    let rows = []; try { rows = JSON.parse(localStorage.getItem("nafas.therapistReviews.v1") || "[]"); } catch (_) {}
    const own = (Array.isArray(rows) ? rows : []).filter(review => review.therapistEmail === email);
    if (!own.length) { root.textContent = "No reviews have been submitted."; return; }
    own.sort((a,b) => String(b.createdAt || "").localeCompare(String(a.createdAt || ""))).forEach(review => { const card = document.createElement("article"), title = document.createElement("h3"), comment = document.createElement("p"); title.textContent = `${review.visibility === "hidden" ? "Hidden by Admin" : "Published"} · ${Number(review.rating)}/5 · ${String(review.createdAt || "").slice(0,10)}`; comment.textContent = review.comment || "No written comment"; card.append(title, comment); root.append(card); });
  }
  let dirty = false; form.addEventListener("input", () => dirty = true); form.addEventListener("change", () => dirty = true);
  form.addEventListener("submit", event => {
    event.preventDefault(); if (!form.reportValidity()) return;
    const get = name => form.elements.namedItem(name)?.value?.trim() || "", requested = {};
    const unavailableDates = String(get("unavailableDates")).split(/[\r\n,]+/).map(value => value.trim()).filter(Boolean);
    if (unavailableDates.some(date => !/^\d{4}-\d{2}-\d{2}$/.test(date) || Number.isNaN(Date.parse(date + "T12:00:00")))) { if (feedback) feedback.textContent = "Unavailable dates must use YYYY-MM-DD format."; return; }
    const workingStart = get("workingStart"), workingEnd = get("workingEnd"); if ((workingStart || workingEnd) && (!workingStart || !workingEnd || workingStart >= workingEnd)) { if (feedback) feedback.textContent = "Enter a valid start and end time for working hours."; return; }
    const comparable = { specialty: [get("specialization"), details.specialty], qualifications: [get("qualifications"), details.qualifications], certificates: [get("certificates"), details.certificates], licenseNumber: [get("licenseNumber"), details.licenseNumber], licenseDocumentName: [get("licenseDocumentName"), details.licenseDocumentName], education: [get("education"), details.education], experience: [get("experience"), details.experience], priceJod: [get("priceJod"), account.therapistIndividualPriceApproval?.amountJod], familyConsultationPriceJod: [get("familyConsultationPriceJod"), account.therapistConsultationPriceApproval?.amountJod] };
    Object.entries(comparable).forEach(([field,[next,approved]]) => { if (next !== "" && String(next) !== String(approved ?? "")) requested[field] = ["experience", "priceJod", "familyConsultationPriceJod"].includes(field) ? Number(next) : next; });
    const pending = Object.keys(requested).length > 0;
    if (pending) {
      const stateApi = window.NafasTherapistState, result = stateApi?.createProfessionalChangeRequest(changeQueue, email, requested, new Date().toISOString(), "profile-change-" + Date.now().toString(36));
      if (!result) { feedback.textContent = changeQueue.some(row => row.therapistEmail === email && row.status === "pending") ? "A professional change request is already awaiting Admin review." : "No valid professional changes could be submitted."; return; }
      changeQueue = result.queue;
      try { localStorage.setItem(queueKey, JSON.stringify(changeQueue)); } catch (_) { feedback.textContent = "Could not save the pending review request."; return; }
    }
    account.therapistProfile = { ...saved, displayName: get("displayName"), contact: get("contact"), languages: get("languages"), formats: get("formats"), duration: get("duration"), availability: Array.from(form.querySelectorAll('[name="availability"]:checked')).map(field => field.value), workingDays: Array.from(form.querySelectorAll('[name="workingDays"]:checked')).map(field => field.value), workingHours: workingStart && workingEnd ? { start: workingStart, end: workingEnd } : {}, unavailableDates: [...new Set(unavailableDates)], notifications: Array.from(form.querySelectorAll('[name="notifications"]:checked')).map(field => field.value) };
    accounts[email] = account;
    try { localStorage.setItem(key, JSON.stringify(accounts)); feedback.textContent = pending ? "Ordinary settings saved. Professional credential and price changes await Admin approval." : "Profile settings saved in this browser."; dirty = false; renderChangeStatus(); }
    catch (_) { feedback.textContent = "Could not save the profile settings in this browser."; }
  });
  form.addEventListener("reset", () => setTimeout(() => { dirty = false; if (feedback) feedback.textContent = "Form reset. Save to update the profile."; }, 0));
  window.addEventListener("beforeunload", event => { if (dirty) { event.preventDefault(); event.returnValue = ""; } });
  window.addEventListener("storage", event => { if (event.key === "nafas.therapistReviews.v1") renderReviews(); });
  renderReviews(); renderChangeStatus();
});
