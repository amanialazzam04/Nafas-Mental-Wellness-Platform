"use strict";
(() => {
  const start=()=>{
    function labels(language) {
      document.querySelectorAll("[data-ar][data-en]").forEach(el=>{
        const value=language==="ar" ? el.dataset.ar : el.dataset.en;
        if(el.textContent!==value) el.textContent=value;
      });
    }
    labels(window.TherapistI18n?.lang() || "en");
    window.addEventListener("nafas:therapist-languagechange",e=>labels(e.detail.language));
    document.dispatchEvent(new CustomEvent("nafas:languagechange",{detail:{language:window.TherapistI18n?.lang() || "en"}}));
    const toggle=document.querySelector(".th-menu-toggle"), side=document.querySelector(".th-sidebar"), scrim=document.querySelector(".th-scrim");
    function close(focus=false){side?.classList.remove("is-open"); if(scrim)scrim.hidden=true; toggle?.setAttribute("aria-expanded","false"); if(focus)toggle?.focus();}
    toggle?.addEventListener("click",()=>{if(side.classList.contains("is-open")){close(true);return;} side.classList.add("is-open");scrim.hidden=false;toggle.setAttribute("aria-expanded","true");side.querySelector("a")?.focus();});
    scrim?.addEventListener("click",()=>close(true));
    document.addEventListener("keydown",e=>{if(e.key==="Escape"){close(side?.classList.contains("is-open"));document.querySelector(".th-account[open]")?.removeAttribute("open");}});
    window.addEventListener("resize",()=>{if(innerWidth>820)close();});
    document.querySelectorAll("[data-therapist-language]").forEach(b=>b.addEventListener("click",()=>{
      window.TherapistI18n?.setLanguage(b.dataset.therapistLanguage);
      document.dispatchEvent(new CustomEvent("nafas:languagechange",{detail:{language:b.dataset.therapistLanguage}}));
    }));
    window.addEventListener("nafas:therapist-languagechange",e=>document.dispatchEvent(new CustomEvent("nafas:languagechange",{detail:e.detail})));
    function openHashDetails(){const target=document.getElementById(location.hash.slice(1));if(target instanceof HTMLDetailsElement)target.open=true;}
    window.addEventListener("hashchange",openHashDetails);openHashDetails();
    const search=document.querySelector("[data-client-search]");
    search?.addEventListener("input",()=>{
      const term=search.value.trim().toLocaleLowerCase();
      const cards=[...document.querySelectorAll("[data-client-card]")];
      cards.forEach(c=>c.hidden=!c.textContent.toLocaleLowerCase().includes(term));
      const empty=document.querySelector("[data-search-empty]"); if(empty)empty.hidden=cards.some(c=>!c.hidden);
    });
    document.querySelectorAll(".th-tabs button[data-panel]").forEach(b=>b.addEventListener("click",()=>{
      const group=b.closest("[data-workspace-tabs]");
      group.querySelectorAll("[data-panel]").forEach(x=>x.setAttribute("aria-pressed",String(x===b)));
      group.querySelectorAll("[data-tab-content]").forEach(p=>p.hidden=p.id!==b.dataset.panel);
    }));
    // Confirm explicit decisions without changing form fields or server validation.
    const confirmations={
      agree:["Submit your approval?","هل تريد إرسال الموافقة؟"],
      decline:["Submit your rejection?","هل تريد إرسال الرفض؟"],
      withdraw:["Submit your withdrawal?","هل تريد إرسال السحب؟"],
      cancel:["Submit this cancellation?","هل تريد إرسال الإلغاء؟"],
      complete:["Mark this session completed? Eligibility is checked by the server.","هل تريد إكمال الجلسة؟ سيتحقق الخادم من الأهلية."]
    };
    document.addEventListener("submit",e=>{
      const key=e.submitter?.dataset.thConfirm, message=confirmations[key];
      if(message && !window.confirm(message[window.TherapistI18n?.lang()==="ar"?1:0])) e.preventDefault();
    });
    document.addEventListener("click",e=>{const menu=document.querySelector(".th-account[open]");if(menu&&!menu.contains(e.target))menu.removeAttribute("open");});
  };
  if(document.readyState==="loading")document.addEventListener("DOMContentLoaded",start);else start();
})();
