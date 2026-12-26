"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const originals = new WeakMap();
  const language = () => window.NafasFamilyI18n?.getLanguage() === "ar" ? "ar" : "en";
  const text = (en, ar) => language() === "ar" ? ar : en;
  const statuses = {Pending:"معلق",Accepted:"مقبول",Confirmed:"مؤكد",Scheduled:"مجدول",
    Completed:"مكتمل",Cancelled:"ملغى",Declined:"مرفوض",Rejected:"مرفوض",
    Approved:"تمت الموافقة",Revoked:"سُحبت الموافقة","Awaiting payment":"بانتظار الدفع"};
  const feedback = {"Consultation request submitted.":"تم إرسال طلب الاستشارة.",
    "Review the consultation details.":"راجع تفاصيل الاستشارة.",
    "Consultation unavailable.":"الاستشارة غير متاحة.",
    "Consultation permission is required.":"يلزم إذن الاستشارة.",
    "An approved price is required.":"يلزم سعر معتمد.",
    "The preferred time is unavailable.":"الوقت المفضل غير متاح."};
  function localize() {
    document.querySelectorAll("[data-fp-ar]").forEach(node => {
      if (!originals.has(node)) originals.set(node, node.textContent);
      node.textContent = language() === "ar" ? node.dataset.fpAr : originals.get(node);
    });
    document.querySelectorAll("[data-fp-status]").forEach(node => {
      const source = node.dataset.fpStatus;
      node.textContent = language() === "ar" ? statuses[source] || source : source;
    });
    document.querySelectorAll("[data-fp-feedback]").forEach(node => {
      if (!originals.has(node)) originals.set(node, node.textContent);
      const source = originals.get(node);
      node.textContent = language() === "ar" ? feedback[source] || source : source;
    });
  }
  function el(tag, cls, content) {
    const node = document.createElement(tag);
    if (cls) node.className = cls;
    if (content !== undefined) node.textContent = content;
    return node;
  }
  const menu = document.querySelector(".fs-account-menu");
  document.addEventListener("click", event => {
    if (menu?.open && !menu.contains(event.target)) menu.open = false;
    const link = event.target.closest('a[href^="#connection-details-"]');
    if (link) {
      const detail = document.getElementById(link.hash.slice(1));
      if (detail instanceof HTMLDetailsElement) detail.open = true;
    }
  });
  document.addEventListener("keydown", event => {
    if (event.key === "Escape" && menu?.open) {
      menu.open = false;
      menu.querySelector("summary")?.focus();
    }
  });
  document.querySelectorAll(".fp-feelings").forEach(group => group.addEventListener("click", event => {
    const button = event.target.closest("button");
    if (!button) return;
    group.querySelectorAll("button").forEach(b => b.setAttribute("aria-pressed", String(b === button)));
  }));
  const breath = document.querySelector("[data-fp-breath]");
  let timer = null, started = 0, phase = -1;
  function breathingLabel() {
    if (!breath) return;
    const status = breath.querySelector("[data-fp-breath-status]");
    if (!timer) {
      status.textContent = text("Ready when you are", "جاهز عندما ترغب");
      return;
    }
    const next = Math.floor((performance.now() - started) / 4000) % 2;
    if (phase !== next) {
      phase = next;
      status.textContent = next === 0 ? text("Breathe in gently", "استنشق بهدوء") : text("Breathe out gently", "ازفر بهدوء");
    }
  }
  if (breath) {
    const start = breath.querySelector("[data-fp-breath-start]"), stop = breath.querySelector("[data-fp-breath-stop]");
    start.addEventListener("click", () => {
      if (timer) return;
      started = performance.now(); phase = -1;
      breath.classList.add("is-running"); start.disabled = true; stop.disabled = false;
      timer = setInterval(breathingLabel, 250); breathingLabel();
    });
    stop.addEventListener("click", () => {
      clearInterval(timer); timer = null; breath.classList.remove("is-running");
      start.disabled = false; stop.disabled = true; breathingLabel(); start.focus();
    });
    window.addEventListener("pagehide", () => { clearInterval(timer); timer = null; });
  }
  document.querySelectorAll("[data-fp-wizard]").forEach(form => {
    const steps = [...form.querySelectorAll("[data-fp-step]")];
    if (steps.length < 2) return;
    let current = 0;
    const actions = el("div", "fp-actions"), back = el("button", "fp-link"), next = el("button", "fp-button");
    back.type = next.type = "button";
    actions.append(back, next); form.append(actions);
    function show(index, focus) {
      current = index;
      steps.forEach((step, i) => { step.hidden = i !== index; });
      back.hidden = index === 0; next.hidden = index === steps.length - 1;
      back.textContent = text("Back", "السابق"); next.textContent = text("Continue", "متابعة");
      if (index === steps.length - 1) {
        const review = form.querySelector("[data-fp-review]");
        review.replaceChildren();
        const list = el("dl", "fp-review");
        steps.slice(0, -1).forEach(step => step.querySelectorAll("input:not([type=hidden]),select,textarea").forEach(field => {
          if (!field.value) return;
          const label = field.closest("label")?.querySelector("span")?.textContent || field.name;
          const value = field.tagName === "SELECT" ? field.selectedOptions[0]?.textContent : field.value;
          list.append(el("dt", "", label), el("dd", "", value || ""));
        }));
        review.append(list);
      }
      if (focus) {
        const field = steps[index].querySelector("input:not([type=hidden]),select,textarea,button");
        field?.focus();
      }
    }
    next.addEventListener("click", () => {
      const invalid = [...steps[current].querySelectorAll("input,select,textarea")].find(field => !field.checkValidity());
      if (invalid) { invalid.reportValidity(); return; }
      show(Math.min(current + 1, steps.length - 1), true);
    });
    back.addEventListener("click", () => show(Math.max(0, current - 1), true));
    form.addEventListener("submit", event => {
      const index = steps.findIndex(step => [...step.querySelectorAll("input,select,textarea")].some(field => !field.checkValidity()));
      if (index >= 0) { event.preventDefault(); show(index, true); steps[index].querySelector(":invalid")?.reportValidity(); }
    });
    form.addEventListener("nafas:language-change", () => show(current, false));
    window.addEventListener("nafas:language-change", () => show(current, false));
    show(0, false);
  });
  let familyData=null;
  function learning() {
    const root = document.querySelector("[data-fp-learning]");
    const domain = window.NafasAcademyDomain, content = window.NafasAcademyContent;
    if (!root || !domain || !content) return;
    if(!familyData)return;
    const ids = domain.lessonIds, categories=window.NafasPracticeScenarios?.categories||[];
    const lessons=familyData.progress.filter(x=>x.itemType===1&&ids.includes(x.itemKey));
    const completed=lessons.filter(x=>x.completedAtUtc).map(x=>ids.indexOf(x.itemKey));
    const practice=familyData.progress.filter(x=>x.itemType===2&&x.completedAtUtc&&categories.includes(x.itemKey)).map(x=>categories.indexOf(x.itemKey));
    const bookmarks=lessons.filter(x=>x.bookmarkedAtUtc).map(x=>x.itemKey);
    const lang = language();
    const count = (n, total) => lang === "ar" ? n + " من " + total + " مكتمل" : n + " of " + total + " completed";
    function progress(name, n, total) {
      root.querySelector("[data-fp-" + name + "-count]").textContent = count(n, total);
      const fill = root.querySelector("[data-fp-" + name + "-fill]");
      fill.style.width = (n / total * 100) + "%"; fill.parentElement.setAttribute("aria-valuenow", String(n));
    }
    progress("academy", completed.length, ids.length); progress("practice", practice.length, 7);
    function lessonLink(id) {
      const path = domain.paths.find(p => p.lessonIds.includes(id));
      return path ? "/Family/Academy?path=" + encodeURIComponent(path.id) + "&lesson=" + encodeURIComponent(id) : "/Family/Academy";
    }
    const lastLesson=lessons.filter(x=>x.lastViewedAtUtc).sort((a,b)=>a.lastViewedAtUtc.localeCompare(b.lastViewedAtUtc)).at(-1)?.itemKey;
    const next = domain.continueLesson(ids, completed, lastLesson, id => ids.indexOf(id));
    root.querySelector("[data-fp-continue]").href = lessonLink(next || ids[0]);
    const last=familyData.attempts[0];
    if(last&&categories.includes(last.itemKey))root.querySelector("[data-fp-practice-continue]").href="/Family/PracticeConversations?scenario="+categories.indexOf(last.itemKey);
    const previews = root.querySelector("[data-fp-scenarios]");
    previews.replaceChildren();
    (window.NafasPracticeScenarios?.scenarios || []).slice(0, 3).forEach((scenario, index) => {
      const card = el("article", "fp-card"), link = el("a", "fp-link", text("Open scenario", "افتح السيناريو"));
      link.href = "/Family/PracticeConversations?scenario=" + index;
      card.append(el("h3", "", scenario[lang].title), link); previews.append(card);
    });
    const paths = root.querySelector("[data-fp-paths]"); paths.replaceChildren();
    domain.paths.forEach(path => {
      const card = el("article", "fp-card"), stats = domain.pathProgress(path, completed), link = el("a", "fp-link", text("Open path", "افتح المسار"));
      link.href = lessonLink(domain.continueLesson(path.lessonIds, completed, null, id => ids.indexOf(id)) || path.lessonIds[0]);
      card.append(el("h3", "", path.title[lang]), el("p", "", path.description[lang]), el("p", "", count(stats.completed, stats.total)), link);
      paths.append(card);
    });
    const saved = root.querySelector("[data-fp-saved]"); saved.replaceChildren();
    if (!bookmarks.length) saved.append(el("p", "", text("Bookmark a lesson to find it here.", "احفظ درسًا ليظهر هنا.")));
    bookmarks.forEach(id => {
      const link = el("a", "fp-link", content.lessons[ids.indexOf(id)][lang].title);
      link.href = lessonLink(id); saved.append(link);
    });
    const awards = root.querySelector("[data-fp-achievements]"); awards.replaceChildren();
    domain.achievements(completed, ids.length).forEach(a => awards.append(el("p", "fp-note", a.title[lang])));
  }
  function dashboard() {
    const root = document.querySelector("[data-fp-dashboard]");
    if (!root) return;
    if(!familyData)return;
    const lessons=familyData.progress.filter(x=>x.itemType===1&&x.completedAtUtc).length;
    const practice=familyData.progress.filter(x=>x.itemType===2&&x.completedAtUtc).length;
    root.querySelector("[data-fp-dashboard-progress]").textContent = text(
      lessons + " of 9 lessons · " + practice + " of 7 scenarios explored",
      "اكتمل " + lessons + " من 9 دروس · تم استكشاف " + practice + " من 7 سيناريوهات");
  }
  function refresh() { phase = -1; localize(); breathingLabel(); learning(); dashboard(); }
  window.addEventListener("nafas:language-change", refresh);
  refresh();
  if(document.querySelector("[data-fp-learning],[data-fp-dashboard]")&&window.NafasFamilyPersistence){
    window.NafasFamilyPersistence.load().then(data=>{familyData=data;refresh();}).catch(()=>window.NafasFamilyPersistence.message());
  }
});
