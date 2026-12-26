"use strict";
document.addEventListener("DOMContentLoaded",()=>{
 const messages=new Map();
 function show(node,english,arabic) {
  if(!node)return;
  messages.set(node,{english,arabic});
  node.textContent=document.documentElement.lang==="ar"?arabic:english;
 }
 document.addEventListener("nafas:languagechange",()=>messages.forEach((v,node)=>show(node,v.english,v.arabic))); const form=document.getElementById("ticket-form"), root=document.getElementById("tickets"), feedback=document.getElementById("feedback");
 const groupForm=document.getElementById("group-report-form"),groupFeedback=document.getElementById("group-report-feedback");
 if(groupForm){
  const select=groupForm.elements.groupId,button=groupForm.querySelector("button");button.disabled=true;
  fetch("/Shared/ReportableGroups",{cache:"no-store"}).then(r=>{if(!r.ok||r.redirected)throw Error();return r.json();}).then(rows=>{for(const g of rows){const o=document.createElement("option");o.value=g.supportGroupId;o.textContent=g.groupName;o.dataset.i18nIgnore="";select.append(o);}button.disabled=!rows.length;}).catch(()=>show(groupFeedback,"Unavailable","غير متاح"));
  groupForm.addEventListener("submit",async e=>{e.preventDefault();button.disabled=true;try{const r=await fetch("/Shared/ReportGroup",{method:"POST",body:new URLSearchParams(new FormData(groupForm))});if(!r.ok||r.redirected)throw Error();groupForm.elements.reason.value="";show(groupFeedback,"Report saved","تم حفظ البلاغ");}catch{show(groupFeedback,"Request unavailable or duplicate","الطلب غير متاح أو مكرر");}finally{button.disabled=false;}});
 }
 if(!form)return;
 async function load(){
  const r=await fetch("/Shared/MyTickets",{cache:"no-store"});if(!r.ok||r.redirected)throw Error();
  root.replaceChildren();for(const t of await r.json()){const p=document.createElement("p");p.dataset.i18nIgnore="";p.textContent=[t.subject,t.status,t.resolution].filter(Boolean).join(" · ");root.append(p);}
 }
 form.addEventListener("submit",async e=>{e.preventDefault();const button=form.querySelector("button");button.disabled=true;
  try{const r=await fetch("/Shared/SubmitTicket",{method:"POST",body:new URLSearchParams(new FormData(form))});if(!r.ok||r.redirected)throw Error();form.reset();show(feedback,"Request saved","تم حفظ الطلب");await load();}
  catch{show(feedback,"Request unavailable or already submitted","الطلب غير متاح أو مكرر");}finally{button.disabled=false;}
 });load().catch(()=>{show(feedback,"Unavailable","غير متاح");});
});
