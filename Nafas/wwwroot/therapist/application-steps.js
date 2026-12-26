"use strict";
(() => {
  const form = document.getElementById("therapist-application-form");
  if (!form) return;
  const labels = [
    ["Professional information","المعلومات المهنية"],
    ["Practice information","معلومات الممارسة"],
    ["Professional documents","المستندات المهنية"],
    ["Review and submit","المراجعة والإرسال"]
  ];
  const fields = [...form.querySelectorAll(":scope > .form-field")];
  const groups = [fields.slice(0,5), fields.slice(5,9), fields.slice(9), []];
  const steps = labels.map((label,index) => {
    const section = document.createElement("section");
    section.className = "th-step";
    section.setAttribute("aria-label",label[0]);
    const heading = document.createElement("h3");
    heading.dataset.ar = label[1]; heading.dataset.en = label[0];
    heading.textContent = window.TherapistI18n?.lang()==="ar" ? label[1] : label[0];
    section.append(heading);
    form.insertBefore(section,form.querySelector(".form-actions"));
    groups[index].forEach(field => section.append(field));
    return section;
  });
  const progress = document.createElement("ol");
  progress.className = "th-step-progress";
  const indicators = labels.map(([en,ar],i) => {
    const li=document.createElement("li");
    li.dataset.ar=(i+1)+". "+ar; li.dataset.en=(i+1)+". "+en;
    li.textContent=window.TherapistI18n?.lang()==="ar" ? li.dataset.ar : li.dataset.en;
    progress.append(li); return li;
  });
  form.before(progress);
  const summary=document.createElement("dl");
  summary.className="th-review";
  steps[3].append(summary);
  const actions=form.querySelector(".form-actions");
  const submit=actions.querySelector("[data-submit-application]");
  function button(en,ar) {
    const b=document.createElement("button"); b.type="button"; b.className="secondary-button";
    b.dataset.en=en; b.dataset.ar=ar; b.textContent=en; return b;
  }
  const back=button("Back","السابق"), next=button("Continue","متابعة");
  steps.forEach(step=>step.querySelectorAll('input[type="file"]').forEach(input=>{
    const clear=document.createElement("button"); clear.type="button"; clear.className="secondary-button";
    clear.dataset.en="Remove selected file"; clear.dataset.ar="إزالة الملف المحدد";
    clear.textContent=clear.dataset.en; clear.hidden=true; input.after(clear);
    input.addEventListener("change",()=>{clear.hidden=!input.files.length;});
    clear.addEventListener("click",()=>{input.value="";clear.hidden=true;input.dispatchEvent(new Event("change",{bubbles:true}));});
  }));
  actions.prepend(back,next);
  let current=0, sending=false;
  function review() {
    summary.replaceChildren();
    fields.forEach(field => {
      const input=field.querySelector("input,select,textarea");
      if (!input) return;
      const label=field.querySelector("label");
      const dt=document.createElement("dt"), dd=document.createElement("dd");
      dt.textContent=label?.textContent || input.name;
      dd.textContent=input.type==="file" ? [...input.files].map(f=>f.name).join(", ") || "—" : input.value || "—";
      dd.dataset.i18nIgnore="";
      summary.append(dt,dd);
    });
  }
  function show(index,focus=true) {
    current=index;
    steps.forEach((s,i)=>s.hidden=i!==index);
    indicators.forEach((li,i)=> i===index ? li.setAttribute("aria-current","step") : li.removeAttribute("aria-current"));
    back.hidden=index===0; next.hidden=index===3; submit.hidden=index!==3;
    if(index===3) review();
    window.TherapistI18n?.scan(progress);
    window.TherapistI18n?.scan(steps[index]);
    if(focus) steps[index].querySelector("h3").setAttribute("tabindex","-1");
    if(focus) steps[index].querySelector("h3").focus();
  }
  function valid(index) {
    for(const input of steps[index].querySelectorAll("input,select,textarea")) {
      if(!input.checkValidity()) { show(index); input.reportValidity(); return false; }
    }
    return true;
  }
  back.addEventListener("click",()=>show(Math.max(0,current-1)));
  next.addEventListener("click",()=>{if(valid(current)) show(Math.min(3,current+1));});
  form.noValidate=true;
  form.dataset.wizardManaged="true";
  form.addEventListener("submit",e=>{
    if(sending || current!==3) {e.preventDefault();return;}
    for(let i=0;i<3;i++) if(!valid(i)) {e.preventDefault();return;}
    sending=true; submit.disabled=true;
    const feedback=form.querySelector("[data-upload-feedback]");
    if(feedback) {
      feedback.dataset.en="Submitting application securely…";
      feedback.dataset.ar="جارٍ إرسال الطلب بأمان…";
      feedback.textContent=window.TherapistI18n?.lang()==="ar" ? feedback.dataset.ar : feedback.dataset.en;
    }
  });
  const invalidStep=steps.findIndex(step=>step.querySelector(".field-validation-error, .input-validation-error"));
  show(invalidStep<0 ? 0 : invalidStep,false);
})();

