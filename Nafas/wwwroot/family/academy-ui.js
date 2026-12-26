"use strict";
(() => {
  const main = document.getElementById("academy-main");
  const domain = window.NafasAcademyDomain, content = window.NafasAcademyContent;
  if (!main || !domain || !content) return;
  const $ = id => document.getElementById(id);
  const labels = {
    en: { hero:"Learn to support with understanding.", start:"Start Learning", journey:"My Learning Journey", paths:"Explore learning paths",
      saved:"Saved lessons", back:"Back to Academy", lessonNavigation:"Lessons in this path", completedCount:"{n} of {total} unique lessons completed",
      pathCount:"{n} of {total} lessons complete", progress:"Learning progress", continue:"Continue Learning", noSaved:"Bookmark a lesson to find it here.",
      noAwards:"Your learning achievements will appear as you complete lessons.", objectives:"Learning objectives", savedAction:"Open saved lesson",
      published:"Published family resources", library:"NAFAS LIBRARY", emptyPublished:"No family resources are published yet.",
      unavailable:"Published resources are currently unavailable.", success:"Lesson completed.", savedFeedback:"Bookmark saved.", removed:"Bookmark removed.",
      completeAll:"All lessons completed", lesson:"Lesson", complete:"Completed", next:"Next Lesson", previous:"Previous Lesson",
      bookmark:"Bookmark Lesson", remove:"Remove Bookmark", mark:"Mark as Completed", review:"Review note", lessonList:"Lesson navigation" },
    ar: { hero:"تعلّم كيف تدعم من تحب بوعي وتفهّم.", start:"ابدأ التعلّم", journey:"رحلتي التعليمية", paths:"استكشف مسارات التعلّم",
      saved:"الدروس المحفوظة", back:"العودة إلى الأكاديمية", lessonNavigation:"دروس هذا المسار", completedCount:"اكتمل {n} من {total} درسًا فريدًا",
      pathCount:"اكتمل {n} من {total} دروس", progress:"تقدّم التعلّم", continue:"متابعة التعلّم", noSaved:"احفظ درسًا ليظهر هنا.",
      noAwards:"ستظهر إنجازاتك التعليمية عند إكمال الدروس.", objectives:"أهداف التعلّم", savedAction:"افتح الدرس المحفوظ",
      published:"موارد العائلة المنشورة", library:"مكتبة نفَس", emptyPublished:"لا توجد موارد عائلية منشورة بعد.",
      unavailable:"الموارد المنشورة غير متاحة حاليًا.", success:"تم إكمال الدرس.", savedFeedback:"تم حفظ الدرس.", removed:"تمت إزالة الحفظ.",
      completeAll:"اكتملت جميع الدروس", lesson:"الدرس", complete:"مكتمل", next:"الدرس التالي", previous:"الدرس السابق",
      bookmark:"حفظ الدرس", remove:"إزالة من المفضلة", mark:"تحديد كمكتمل", review:"ملاحظة المراجعة", lessonList:"التنقل بين الدروس" }
  };
  const ids = domain.lessonIds;
  const api = window.NafasFamilyPersistence;
  let completed = [], bookmarks = [], history = [], lastLesson = null;
  let lang = window.NafasFamilyI18n?.getLanguage() || "ar", selection = null, request = 0;
  const el = (tag, cls, text) => { const e = document.createElement(tag); if (cls) e.className = cls; if (text !== undefined) e.textContent = text; return e; };
  const fmt = (s, n, total) => s.replace("{n}", n).replace("{total}", total);
  const icons = {
    depression:"M4 17h16M5 13h14M7 9h10M9 5h6", anxiety:"M3 12h4l3-6 4 12 3-6h4",
    communication:"M4 5h16v12H9l-5 4z M8 9h8M8 13h5", "emotional-support":"M12 20s-8-5-8-11a4 4 0 0 1 8-1 4 4 0 0 1 8 1c0 6-8 11-8 11z",
    "self-care":"M12 21c-5 0-8-4-8-9 5 0 8 3 8 9z M12 21c5 0 8-4 8-9-5 0-8 3-8 9z M12 13V4",
    "crisis-awareness":"M12 3l8 3v6c0 5-4 8-8 10-4-2-8-5-8-10V6z M9 12l2 2 4-5"
  };
  function icon(id) {
    const ns="http://www.w3.org/2000/svg", svg=document.createElementNS(ns,"svg"), path=document.createElementNS(ns,"path");
    svg.setAttribute("viewBox","0 0 24 24"); svg.setAttribute("aria-hidden","true"); path.setAttribute("d",icons[id] || icons.communication);
    svg.append(path); return svg;
  }
  function button(text, cls, action) { const b=el("button",cls,text); b.type="button"; b.addEventListener("click",action); return b; }
  function urlFor(value) {
    const url=new URL(location.href); url.searchParams.delete("path"); url.searchParams.delete("lesson");
    if(value){url.searchParams.set("path",value.path);url.searchParams.set("lesson",value.lesson);} return url;
  }
  function parseSelection() {
    const params=new URL(location.href).searchParams, path=domain.paths.find(p=>p.id===params.get("path"));
    return path && path.lessonIds.includes(params.get("lesson")) ? {path:path.id,lesson:params.get("lesson")} : null;
  }
  function navigate(path, lesson, push=true) {
    const p=domain.paths.find(x=>x.id===path);
    selection=p && p.lessonIds.includes(lesson) ? {path,lesson} : null;
    if(selection && matchMedia("(max-width: 800px)").matches)$("academy-lesson-nav").open=false;
    if(push) window.history.pushState({}, "", urlFor(selection));
    if(selection) {
      const key=selection.lesson;
      void api.post("UpdateFamilyLesson",{itemKey:key,operation:"view"}).then(row=>{
        history=domain.recordHistory(history,key,row.lastViewedAtUtc+"Z"); lastLesson=key;
      }).catch(()=>api.message());
    }
    render(); window.scrollTo({top:0,behavior:"auto"});
    if(selection) $("lesson-title")?.focus({preventScroll:true}); else $("paths-title")?.focus({preventScroll:true});
  }
  function openId(id) { const p=domain.paths.find(x=>x.lessonIds.includes(id)); if(p) navigate(p.id,id); }
  function continueLearning(path) {
    const order=path ? path.lessonIds : ids;
    if(!completed.length) { if(path) navigate(path.id,order[0]); else openId(order[0]); return; }
    const last=lastLesson;
    const next=domain.continueLesson(order,completed,last,id=>ids.indexOf(id));
    if(next) { if(path) navigate(path.id,next); else openId(next); }
    else if(path) navigate(path.id,path.lessonIds[0]);
  }
  function renderOverview() {
    const l=labels[lang], total=ids.length, n=completed.length, percent=Math.round(n/total*100);
    $("progress-count").textContent=percent+"%";
    $("progress-description").textContent=fmt(l.completedCount,n,total);
    $("progress-fill").style.width=percent+"%"; $("academy-progress").setAttribute("aria-valuenow",String(percent));
    $("academy-progress").setAttribute("aria-label",l.progress);
    $("academy-start").textContent=n===total?l.completeAll:n?l.continue:labels[lang].start;
    $("academy-start").disabled=n===total;
    $("academy-continue").textContent=n===total?l.completeAll:n?l.continue:l.start || content.text[lang].continueLearning;
    if(!n) $("academy-continue").textContent=content.text[lang].continueLearning.replace(lang==="en"?"Continue Learning":"متابعة التعلّم",l.start);
    $("academy-continue").disabled=n===total;
    const grid=$("academy-paths"); grid.replaceChildren();
    domain.paths.forEach(path=>{
      const stats=domain.pathProgress(path,completed), card=el("article","ac-path-card"), img=el("img","ac-cover");
      img.src="/family/assets/academy/"+path.id+".jpg"; img.alt=""; img.loading="lazy"; img.width=900; img.height=600;
      const body=el("div","ac-path-body"), mark=el("span","ac-icon"); mark.append(icon(path.id));
      body.append(mark,el("h3","",path.title[lang]),el("p","",path.description[lang]));
      const bar=el("div","ac-progress"), fill=el("span"); bar.setAttribute("role","progressbar");
      bar.setAttribute("aria-label",path.title[lang]);bar.setAttribute("aria-valuemin","0");bar.setAttribute("aria-valuemax","100");bar.setAttribute("aria-valuenow",String(stats.percentage));fill.style.width=stats.percentage+"%";bar.append(fill);
      const action=button(stats.completed?l.continue:labels[lang].start,"ac-link",()=>continueLearning(path));
      body.append(el("p","ac-meta",fmt(l.pathCount,stats.completed,stats.total)),bar,action);
      card.append(img,body);grid.append(card);
    });
    const awards=$("academy-achievements"), saved=$("academy-saved"); awards.replaceChildren();saved.replaceChildren();
    const earned=domain.achievements(completed,total);
    if(!earned.length) awards.append(el("p","ac-muted",l.noAwards));
    earned.forEach(a=>awards.append(el("p","ac-award",a.title[lang])));
    if(!bookmarks.length) saved.append(el("p","ac-muted",l.noSaved));
    bookmarks.forEach(id=>saved.append(button(content.lessons[ids.indexOf(id)][lang].title,"ac-saved-link",()=>openId(id))));
    let historyPanel=$("academy-history");
    if(!historyPanel){historyPanel=el("details","ac-history");historyPanel.id="academy-history";$("academy-continue").closest(".ac-journey").append(historyPanel);}
    historyPanel.replaceChildren(el("summary","",content.text[lang].historyTitle));
    const entries=history.filter(entry=>entry&&ids.includes(entry.lessonId)).slice().reverse();
    if(!entries.length)historyPanel.append(el("p","ac-muted",content.text[lang].noHistory));
    entries.forEach(entry=>historyPanel.append(button(content.lessons[ids.indexOf(entry.lessonId)][lang].title,"ac-saved-link",()=>openId(entry.lessonId))));
  }
  function renderReader() {
    if(!selection)return;
    const path=domain.paths.find(p=>p.id===selection.path), id=selection.lesson, index=path.lessonIds.indexOf(id);
    const lesson=content.lessons[ids.indexOf(id)][lang], l=labels[lang], t=content.text[lang], nav=$("academy-lesson-list"), article=$("academy-article");
    nav.replaceChildren();article.replaceChildren();
    path.lessonIds.forEach((item,i)=>{
      const title=content.lessons[ids.indexOf(item)][lang].title;
      const b=button((completed.includes(ids.indexOf(item))?"✓ ":String(i+1)+". ")+title,"ac-lesson-nav-link",()=>navigate(path.id,item));
      if(item===id)b.setAttribute("aria-current","page"); nav.append(b);
    });
    article.append(el("p","ac-kicker",path.title[lang]),el("p","ac-meta",l.lesson+" "+(index+1)+" · "+lesson.minutes+" "+t.minutes));
    const title=el("h1","",lesson.title);title.id="lesson-title";title.tabIndex=-1;article.append(title);
    const note=el("p","ac-review",t.sampleReview);article.append(note);
    const prose=el("div","ac-prose");lesson.paragraphs.forEach(p=>prose.append(el("p","",p)));article.append(prose);
    const objectives=el("section","ac-objectives");objectives.append(el("h2","",l.objectives));
    const ul=el("ul");path.objectives[lang].forEach(o=>ul.append(el("li","",o)));objectives.append(ul);article.append(objectives);
    const takeaway=el("aside","ac-takeaway");takeaway.append(el("strong","",t.keyTakeaway),el("p","",lesson.takeaway));article.append(takeaway);
    const feedback=el("p","ac-feedback");feedback.setAttribute("role","status");
    async function complete() {
      const n=ids.indexOf(id);if(completed.includes(n))return;
      const updated=[...completed,n].sort((a,b)=>a-b);
      try { await api.post("UpdateFamilyLesson",{itemKey:id,operation:"complete"}); } catch (_) { api.message(); return; }
      completed=updated;feedback.textContent=l.success;completeButton.disabled=true;completeButton.textContent=l.complete;
      const active=nav.querySelector('[aria-current="page"]');if(active)active.textContent="✓ "+lesson.title;
    }
    const quiz=el("section","ac-quiz");quiz.append(el("h2","",t.quiz),el("p","",lesson.question));
    lesson.choices.forEach((choice,i)=>quiz.append(button(choice,"ac-quiz-option",async ()=>{
      if(i===lesson.answer){await complete();if(completed.includes(ids.indexOf(id)))feedback.textContent=t.correct+" "+(lesson.explanations?.[i]||lesson.takeaway);}
      else feedback.textContent=t.incorrect+" "+(lesson.explanations?.[i]||"");
    })));article.append(quiz,feedback);
    const controls=el("div","ac-controls");
    const bookmark=button(bookmarks.includes(id)?l.remove:l.bookmark,"ac-secondary",async ()=>{
      const updated=domain.toggleBookmark(bookmarks,id);
      try { await api.post("UpdateFamilyLesson",{itemKey:id,operation:updated.includes(id)?"bookmark":"unbookmark"}); } catch (_) { api.message(); return; }
      bookmarks=updated;bookmark.textContent=bookmarks.includes(id)?l.remove:l.bookmark;feedback.textContent=bookmarks.includes(id)?l.savedFeedback:l.removed;
    });
    const completeButton=button(completed.includes(ids.indexOf(id))?l.complete:l.mark,"ac-primary",complete);
    completeButton.disabled=completed.includes(ids.indexOf(id));
    const prev=button(l.previous,"ac-secondary",()=>navigate(path.id,path.lessonIds[index-1]));prev.disabled=index===0;
    const next=button(l.next,"ac-secondary",()=>navigate(path.id,path.lessonIds[index+1]));next.disabled=index===path.lessonIds.length-1;
    controls.append(bookmark,completeButton,prev,next);article.append(controls);
  }
  async function loadPublished() {
    const root=$("admin-published-content"), seq=++request, language=lang;
    try {
      const response=await fetch("/Shared/Published?audience=Family&language="+language);
      if(!response.ok||response.redirected)throw Error();
      const rows=await response.json();if(seq!==request)return;root.replaceChildren();
      if(!rows.length)root.append(el("p","ac-muted",labels[language].emptyPublished));
      rows.forEach(r=>{const card=el("article","ac-published-item");card.append(el("h3","",r.title),el("p","",r.body));root.append(card);});
    }catch(_){if(seq===request)root.replaceChildren(el("p","ac-muted",labels[language].unavailable));}
  }
  function render() {
    const l={...content.text[lang],...labels[lang]};
    document.querySelectorAll("[data-ac-label]").forEach(e=>e.textContent=l[e.dataset.acLabel]||e.textContent);
    const help=document.querySelector('#family-sidebar a[href="/Shared/HelpSupport"]');
    if(help){const name=lang==="ar"?"المساعدة والدعم":"Help & Support";help.dataset.i18nIgnore="";help.querySelector(".fs-nav-label").textContent=name;help.title=name;}
    $("academy-overview").hidden=!!selection;$("academy-reader").hidden=!selection;
    renderOverview();renderReader();
  }
  function setLanguage(value) {
    if(value!=="ar"&&value!=="en")return;
    const changed=lang!==value;lang=value;document.title=content.text[lang].documentTitle;
    render();if(changed)void loadPublished();
  }
  $("academy-start").addEventListener("click",()=>continueLearning());
  $("academy-continue").addEventListener("click",()=>continueLearning());
  $("academy-back").addEventListener("click",()=>navigate(null,null));
  $("paths-title").tabIndex=-1;
  const narrow=matchMedia("(max-width: 800px)");
  if(narrow.matches)$("academy-lesson-nav").open=false;
  narrow.addEventListener("change",e=>{$("academy-lesson-nav").open=!e.matches;});
  window.addEventListener("popstate",()=>{selection=parseSelection();render();});
  window.addEventListener("nafas:language-change",e=>setLanguage(e.detail?.language));
  document.addEventListener("DOMContentLoaded",async ()=>{
    main.inert=true;
    try {
      const data=await api.load(), lessons=data.progress.filter(x=>x.itemType===1&&ids.includes(x.itemKey));
      completed=lessons.filter(x=>x.completedAtUtc).map(x=>ids.indexOf(x.itemKey));
      bookmarks=lessons.filter(x=>x.bookmarkedAtUtc).map(x=>x.itemKey);
      history=lessons.filter(x=>x.lastViewedAtUtc).sort((a,b)=>a.lastViewedAtUtc.localeCompare(b.lastViewedAtUtc))
        .map(x=>({lessonId:x.itemKey,firstViewedAt:x.firstViewedAtUtc,lastViewedAt:x.lastViewedAtUtc}));
      lastLesson=history.at(-1)?.lessonId||null;
      lang=window.NafasFamilyI18n?.getLanguage()||lang;selection=parseSelection();setLanguage(lang);void loadPublished();
      if(selection) navigate(selection.path,selection.lesson,false);
    } catch (_) { api.message(); }
    finally { main.inert=false; }
  });
})();
