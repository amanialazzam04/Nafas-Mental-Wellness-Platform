"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const app = document.querySelector("[data-session-app]");
  if (!app) return;
  const sections = [...app.querySelectorAll("[data-session-section]")];
  const tabs = [...app.querySelectorAll("[data-session-tab]")];
  const valid = ["landing","therapists","groups","bookings"];
  const original = new WeakMap();
  const statuses = {
    Pending:"معلق", Accepted:"مقبول", Declined:"مرفوض", Rejected:"مرفوض",
    Scheduled:"مجدول", Completed:"مكتمل", Cancelled:"ملغى", Canceled:"ملغى",
    Requested:"مطلوب", Waitlisted:"في قائمة الانتظار", Reserved:"محجوز", Expired:"منتهي", Approved:"موافق عليه", Revoked:"مسحوب",
    Online:"عن بُعد", "In person":"حضوري"
  };
  const notices = {
    "Consultation request submitted.":"تم إرسال طلب الاستشارة.",
    "Review the consultation details.":"راجع تفاصيل الاستشارة.",
    "Consultation unavailable.":"الاستشارة غير متاحة.",
    "Consultation permission is required.":"يلزم إذن الاستشارة.",
    "An approved price is required.":"يلزم سعر معتمد.",
    "The preferred time is unavailable.":"الوقت المفضل غير متاح.",
    "Request submitted.":"تم إرسال الطلب.",
    "Participation is unavailable until subscription eligibility is verified.":"المشاركة غير متاحة حتى التحقق من أهلية الاشتراك.",
    "Request cancelled.":"تم إلغاء الطلب.",
    "Cancellation unavailable.":"الإلغاء غير متاح."
  };
  const language = () => window.NafasPersonalI18n?.getLanguage() || document.documentElement.lang;
  function localize() {
    const ar = language() === "ar";
    app.querySelectorAll("[data-session-ar]").forEach(el => {
      const node = [...el.childNodes].find(n => n.nodeType === Node.TEXT_NODE && n.nodeValue.trim());
      if (!node) return;
      if (!original.has(node)) original.set(node,node.nodeValue);
      const source = original.get(node);
      node.nodeValue = ar ? source.replace(source.trim(),el.dataset.sessionAr) : source;
    });
    app.querySelectorAll("[data-session-status]").forEach(el => {
      el.textContent = ar ? (statuses[el.dataset.sessionStatus] || el.dataset.sessionStatus) : el.dataset.sessionStatus;
    });
    app.querySelectorAll("[data-session-notice]").forEach(el => {
      el.textContent = ar ? (notices[el.dataset.sessionNotice] || el.dataset.sessionNotice) : el.dataset.sessionNotice;
    });
    app.querySelectorAll("[data-session-label-ar]").forEach(el => {
      if (!original.has(el)) original.set(el,el.getAttribute("aria-label"));
      el.setAttribute("aria-label",ar ? el.dataset.sessionLabelAr : original.get(el));
    });
    document.querySelectorAll("[data-consultation-wizard]").forEach(form => updateStep(form));
  }
  function show(section, push) {
    if (!valid.includes(section)) section = "landing";
    app.dataset.currentSection = section;
    sections.forEach(el => { el.hidden = el.dataset.sessionSection !== section; });
    app.querySelectorAll(".sessions-tabs [data-session-tab]").forEach(el => {
      if (el.dataset.sessionTab === section) el.setAttribute("aria-current","page");
      else el.removeAttribute("aria-current");
    });
    if (push) {
      const url = new URL(location.href);
      url.search = ""; url.hash = "";
      if (section !== "landing") url.searchParams.set("section",section);
      history.pushState({section},"",url);
      document.querySelector(".sessions-tabs")?.scrollIntoView({block:"start",behavior:"auto"});
    }
  }
  tabs.forEach(tab => tab.addEventListener("click",e => {
    if (e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
    e.preventDefault(); show(tab.dataset.sessionTab,true);
  }));
  window.addEventListener("popstate",() => show(new URLSearchParams(location.search).get("section") || "landing",false));
  show(app.dataset.currentSection,false);

  const filters = [...app.querySelectorAll("[data-filter]")];
  const normalize = value => String(value || "").trim().toLocaleLowerCase();
  function filterDirectory() {
    const f = Object.fromEntries(filters.map(el => [el.dataset.filter,el.value]));
    let shown = 0;
    app.querySelectorAll("[data-therapist-card]").forEach(card => {
      const d = card.dataset;
      const match = normalize(d.name).includes(normalize(f.name)) &&
        (!f.specialty || d.specialty === f.specialty) &&
        (!f.format || d.formats.split("|").includes(f.format)) &&
        (!f.language || d.language === f.language) &&
        (!f.price || (d.price !== "" && Number(d.price) <= Number(f.price)));
      card.hidden = !match; if (match) shown++;
    });
    const empty = app.querySelector("[data-directory-empty]");
    if (empty) empty.hidden = shown > 0 || !app.querySelector("[data-therapist-card]");
  }
  filters.forEach(el => el.addEventListener("input",filterDirectory));
  app.querySelector("[data-reset-filters]")?.addEventListener("click",() => { filters.forEach(el => el.value = ""); filterDirectory(); });
  const groupSearch = app.querySelector("[data-group-search]");
  function filterGroups() {
    let shown = 0;
    app.querySelectorAll("[data-group-card]").forEach(card => {
      const match = normalize(card.dataset.search).includes(normalize(groupSearch?.value));
      card.hidden = !match; if (match) shown++;
    });
    const empty = app.querySelector("[data-group-empty]");
    if (empty) empty.hidden = shown > 0 || !app.querySelector("[data-group-card]");
  }
  groupSearch?.addEventListener("input",filterGroups);
  app.querySelector("[data-group-reset]")?.addEventListener("click",() => { groupSearch.value=""; filterGroups(); });

  const steps = new WeakMap();
  const dialogTriggers = new WeakMap();
  function updateStep(form) {
    const step = steps.get(form) || 0;
    form.querySelectorAll("[data-step]").forEach(el => { el.hidden = Number(el.dataset.step) !== step; });
    const back = form.querySelector("[data-step-back]"), next = form.querySelector("[data-step-next]"), submit = form.querySelector("[data-step-submit]");
    back.hidden = step === 0; next.hidden = step === 2; submit.hidden = step !== 2;
    const label = form.closest("dialog").querySelector("[data-step-label]");
    label.textContent = language() === "ar" ? "الخطوة " + (step+1) + " من 3" : "Step " + (step+1) + " of 3";
    if (step === 2) form.querySelectorAll("[data-review]").forEach(el => {
      const field = form.elements[el.dataset.review];
      let value = field?.value || "—";
      if (el.dataset.review === "Format") value = language() === "ar" ? (statuses[value] || value) : value;
      if (el.dataset.review === "PreferredLocalDateTime" && field?.value) {
        const date = new Date(field.value);
        if (!Number.isNaN(date.getTime())) value = new Intl.DateTimeFormat(language() === "ar" ? "ar-JO" : "en-GB",{dateStyle:"medium",timeStyle:"short"}).format(date);
      }
      el.textContent = value;
    });
  }
  function validStep(form) {
    const step = steps.get(form) || 0;
    return [...form.querySelector('[data-step="'+step+'"]').querySelectorAll("input,select,textarea")].every(el => el.reportValidity());
  }
  app.querySelectorAll("[data-consultation-wizard]").forEach(form => {
    steps.set(form,0); updateStep(form);
    form.querySelector("[data-step-next]").addEventListener("click",() => {
      if (!validStep(form)) return;
      steps.set(form,Math.min(2,(steps.get(form)||0)+1)); updateStep(form);
      form.querySelector('[data-step="'+steps.get(form)+'"]')?.querySelector("input,select,textarea")?.focus();
    });
    form.querySelector("[data-step-back]").addEventListener("click",() => { steps.set(form,Math.max(0,(steps.get(form)||0)-1)); updateStep(form); });
    form.addEventListener("submit",e => {
      if ((steps.get(form)||0) !== 2 || !validStep(form)) { e.preventDefault(); return; }
      form.querySelector("[data-step-submit]").disabled = true;
    });
  });
  app.addEventListener("click",e => {
    const open = e.target.closest("[data-dialog-open]");
    if (open) {
      const dialog = document.getElementById(open.dataset.dialogOpen);
      if (!dialog) return;
      const previous = open.closest("dialog");
      if (previous?.open) previous.close();
      dialogTriggers.set(dialog,previous ? app.querySelector('[data-dialog-open="'+previous.id+'"]') : open);
      const form = dialog.querySelector("[data-consultation-wizard]");
      if (form) { form.reset(); steps.set(form,0); updateStep(form); }
      dialog.showModal();
    }
    const close = e.target.closest("[data-dialog-close]");
    if (close) close.closest("dialog")?.close();
  });
  app.querySelectorAll("dialog").forEach(dialog => dialog.addEventListener("close",() => dialogTriggers.get(dialog)?.focus()));
  app.querySelectorAll("form[data-once-submit],form[data-confirm-cancel]").forEach(form => form.addEventListener("submit",e => {
    if (form.hasAttribute("data-confirm-cancel") && !window.confirm(language() === "ar" ? "هل تريد إرسال طلب الإلغاء؟" : "Submit this cancellation request?")) { e.preventDefault(); return; }
    if (!e.defaultPrevented) setTimeout(() => form.querySelectorAll('button[type="submit"],button:not([type])').forEach(button => { button.disabled=true; }),0);
  }));
  window.addEventListener("pageshow",() => app.querySelectorAll("button:disabled").forEach(button => { button.disabled=false; }));
  window.addEventListener("nafas:languagechange",localize);
  localize();

  // Keep the Guide separate from the page's controls on narrow screens.
  const panel = document.querySelector(".ng-panel"), layout = document.querySelector(".app-layout");
  const launcher = document.querySelector(".ng-launcher"), narrow = matchMedia("(max-width:1199px)");
  if (panel && layout && launcher) {
    let position=0, open=false;
    launcher.addEventListener("click",() => { if (narrow.matches) position=layout.scrollTop; },true);
    layout.addEventListener("scroll",() => { if (open && narrow.matches) position=layout.scrollTop; },{passive:true});
    new MutationObserver(() => {
      const next=!panel.hidden;
      if (next===open) return;
      open=next;
      if (!narrow.matches) return;
      if (open) { const saved=position; requestAnimationFrame(() => { layout.scrollTop=saved; }); }
      else { const saved=position; requestAnimationFrame(() => { layout.scrollTop=saved; }); }
    }).observe(panel,{attributes:true,attributeFilter:["hidden"]});
  }
});
