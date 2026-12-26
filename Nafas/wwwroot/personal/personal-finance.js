"use strict";
document.addEventListener("DOMContentLoaded",()=>{
 const token=document.querySelector('#personal-server-token input[name="__RequestVerificationToken"]')?.value;
 const labelsAr={"Active free trial":"التجربة المجانية نشطة","Active":"الاشتراك نشط",
   "Trial already used":"استُخدمت التجربة المجانية","Pending":"قيد الانتظار",
   "No verified subscription":"لا يوجد اشتراك موثّق","Prepare payment":"تجهيز الدفع",
   "Upgrade to paid plan":"الترقية إلى الاشتراك المدفوع","Remaining trial time":"الوقت المتبقي للتجربة",
   "Payment pending; your trial remains active.":"الدفع قيد الانتظار وتبقى التجربة نشطة."};
 const tr=s=>document.body.classList.contains("personal-final")
   ? (window.NafasPersonalI18n?.getLanguage()==="ar" ? labelsAr[s]||s : s)
   : (window.NafasPersonalI18n?.t(s)||s);
 const translated=(node,key)=>{node.dataset.subscriptionLabel=key;node.textContent=tr(key);};
 window.addEventListener("nafas:languagechange",()=>{
   document.querySelectorAll("[data-subscription-label]").forEach(n=>translated(n,n.dataset.subscriptionLabel));
 });
 async function get(path){const r=await fetch(path,{cache:"no-store"});if(!r.ok||r.redirected)throw Error();return r.json();}
 async function post(path,data){const body=new URLSearchParams(data);body.set("__RequestVerificationToken",token);const r=await fetch(path,{method:"POST",body});if(!r.ok||r.redirected)throw Error();}
 const sub=document.getElementById("personal-subscription-status");
 if(sub)get("/Personal/SubscriptionData").then(d=>{
   translated(sub,d.activeTrial?"Active free trial":d.paidAccess?"Active":d.trial?"Trial already used":d.current?.subscriptionStatus==="Pending"?"Pending":"No verified subscription");
   if(d.activeTrial && d.current?.subscriptionStatus==="Pending"){
     const pending=document.createElement("p");pending.setAttribute("role","status");
     translated(pending,"Payment pending; your trial remains active.");sub.after(pending);
   }
   if(d.paidAccess && d.current?.subscriptionStatus==="Active"){
     const f=document.createElement("form");f.method="post";f.action="/Payments/CancelRenewal";
     for(const [k,v] of Object.entries({type:"Personal",__RequestVerificationToken:token})){const i=document.createElement("input");i.type="hidden";i.name=k;i.value=v;f.append(i);}
     const b=document.createElement("button");b.textContent=tr("Cancel renewal");f.append(b);sub.after(f);
   }
   if(d.activeTrial && d.trial?.trialEndsAt) {
     const timer=document.createElement("span"); sub.after(timer);
     const tick=()=>{const ms=Math.max(0,new Date(d.trial.trialEndsAt+"Z").getTime()-Date.now());timer.textContent=tr("Remaining trial time")+": "+Math.floor(ms/3600000)+"h "+Math.floor(ms%3600000/60000)+"m";};
     tick();setInterval(tick,60000);window.addEventListener("nafas:languagechange",tick);
   }
   if(d.trialEligible) {
     const b=document.createElement("button");b.type="button";b.className="outline-button";b.textContent=tr("Start Free Trial");b.disabled=!d.trialActivationAvailable;
     if(b.disabled)b.title=tr("Trial configuration unavailable");
     b.onclick=async()=>{try{await post("/Personal/StartFreeTrial",new URLSearchParams());location.reload();}catch{sub.textContent=tr("Request failed");b.disabled=true;}};
     sub.after(b);
   }
   if(d.current) { const dates=document.createElement("p"); const values=(d.activeTrial
       ? [d.trial?.validFrom,d.trial?.trialEndsAt]
       : [d.current.validFrom,d.current.validTo]).filter(Boolean);
     const renderDates=()=>{dates.textContent=values.map(x=>document.body.classList.contains("personal-final")
       ? new Date(/(?:Z|[+-]\d\d:\d\d)$/.test(x)?x:x+"Z").toLocaleString(document.documentElement.lang==="ar"?"ar-JO":"en-GB")
       : new Date(x+"Z").toLocaleString()).join(" · ");};
     renderDates(); if(dates.textContent) sub.after(dates);
     if(document.body.classList.contains("personal-final")) window.addEventListener("nafas:languagechange",renderDates);
   }
   const list=document.getElementById("personal-subscription-plans");
   if(!d.plans.length) list.textContent=tr("No approved plans available");
   d.plans.forEach(p=>{const el=document.createElement("p");
     if(document.body.classList.contains("personal-final")) {
       const code=document.createElement("span"),period=document.createElement("span");
       code.dataset.i18nIgnore="";code.textContent=p.planCode+" · "+p.price+" "+p.currencyCode;period.textContent=p.billingPeriodCode;el.append(code,period);
     } else el.textContent=p.planCode+" · "+p.price+" "+p.currencyCode+" · "+p.billingPeriodCode;
     if(!d.paidAccess){
       const b=document.createElement("button");b.type="button";translated(b,d.activeTrial?"Upgrade to paid plan":"Prepare payment");b.onclick=()=>{const f=document.createElement("form");f.method="post";f.action="/Payments/Prepare";for(const [k,v] of Object.entries({target:"Personal",id:p.planId,__RequestVerificationToken:token})){const i=document.createElement("input");i.type="hidden";i.name=k;i.value=v;f.append(i);}document.body.append(f);f.submit();};el.append(b);
     }
     list.append(el);});
 }).catch(()=>sub.textContent=tr("Unavailable"));
 const dashboard=document.getElementById("subscription-dashboard-summary");
 if(dashboard) {
   let dashboardStatus;
   const renderDashboardStatus=()=>{
     if(!dashboardStatus)return;
     const d=dashboardStatus;
     dashboard.hidden=false;
     dashboard.querySelector("[data-subscription-status]").textContent=d.activeTrial?tr("Active free trial"):d.paidAccess?tr("Active"):tr("No verified subscription");
     dashboard.querySelector("[data-subscription-description]").textContent=tr("Manage subscription");
   };
   get("/Personal/SubscriptionData").then(d=>{dashboardStatus=d;renderDashboardStatus();}).catch(()=>{});
   window.addEventListener("nafas:languagechange",renderDashboardStatus);
 }
 const pref=document.getElementById("personal-preferences-form");
 if(pref){
   const options={goal:["emotional-wellbeing","understand-feelings","daily-habits","manage-stress","professional-support"],interest:["mindfulness","relationships","sleep","emotions"],activity:["breathing","journaling","movement"]};
   const labels={"emotional-wellbeing":"Emotional wellbeing","understand-feelings":"Understand feelings","daily-habits":"Daily habits","manage-stress":"Manage stress","professional-support":"Professional support",mindfulness:"Mindfulness",relationships:"Relationships",sleep:"Sleep",emotions:"Emotions",breathing:"Breathing",journaling:"Journaling",movement:"Movement",listen:"Supportive listening",learn:"Clear information",steps:"Practical steps"};
   const label=v=>document.body.classList.contains("personal-final") ? (labels[v]||v) : v;
   const field=document.getElementById("personal-preferences-fields");
   for(const [name,values] of Object.entries(options))values.forEach(v=>{
     const l=document.createElement("label"),i=document.createElement("input");i.type="checkbox";i.name=name;i.value=v;l.append(i,document.createTextNode(tr(label(v))));field.append(l);
   });
   const select=document.createElement("select");select.name="supportStyle";["","listen","learn","steps"].forEach(v=>{const o=document.createElement("option");o.value=v;o.textContent=tr(label(v)||"No preference");select.append(o);});field.append(select);
   get("/Personal/Preferences").then(p=>{for(const i of field.querySelectorAll("input"))i.checked=({goal:p.goals,interest:p.interests,activity:p.activities}[i.name]||[]).includes(i.value);select.value=p.supportStyle||"";}).catch(()=>{});
   pref.addEventListener("submit",async e=>{e.preventDefault();try{await post("/Personal/SavePreferences",new FormData(pref));document.getElementById("preferences-feedback").textContent=tr("Preferences saved.");}catch{document.getElementById("preferences-feedback").textContent=tr("Could not save or load your data. Please try again.");}});
 }
 const form=document.getElementById("trusted-contact-form"), list=document.getElementById("trusted-contact-list"),feedback=document.getElementById("contact-feedback");
 async function contacts(){if(!list)return;const rows=await get("/Personal/Contacts");list.replaceChildren();rows.forEach(c=>{
   const row=document.createElement("p");row.textContent=c.contactName+" · "+c.relationship+" · "+c.consentStatus;
   const edit=document.createElement("button");edit.type="button";edit.textContent=tr("Edit");edit.onclick=()=>{for(const [k,v] of Object.entries({contactId:c.trustedContactId,name:c.contactName,email:c.contactEmail,phone:c.contactPhone,relationship:c.relationship}))form.elements[k].value=v??"";};
   const remove=document.createElement("button");remove.type="button";remove.textContent=tr("Remove");remove.onclick=async()=>{if(!confirm(tr("Remove contact?")))return;try{await post("/Personal/RemoveContact",new URLSearchParams({contactId:c.trustedContactId}));await contacts();}catch{feedback.textContent=tr("Request failed");}};
   row.append(edit,remove);list.append(row);
 });}
 if(form){contacts().catch(()=>feedback.textContent=tr("Request failed"));form.addEventListener("submit",async e=>{e.preventDefault();const d=new FormData(form);if(!d.get("contactId"))d.delete("contactId");try{await post("/Personal/SaveContact",d);form.reset();await contacts();feedback.textContent=tr("Saved.");}catch{feedback.textContent=tr("Request failed");}});}
});
