"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const $=id=>document.getElementById(id);
  function updateLanguageLabel(){const el=$("family-profile-language");if(el)el.textContent=window.NafasFamilyI18n?.getLanguage()==="en"?"English":"العربية";}
  window.addEventListener("nafas:language-change",updateLanguageLabel);updateLanguageLabel();
  const status=$("family-subscription-status"),description=$("family-subscription-description"),list=$("family-subscription-plans");
  if(!status||!description)return;
  document.querySelectorAll("[data-family-request]").forEach(button=>button.addEventListener("click",()=>{
    const state=window.NafasFamilyState;
    if(!state)return;
    const requests=state.read("supportRequests",[]),next=Array.isArray(requests)?requests:[];
    next.push({id:"fr-"+Date.now().toString(36),type:button.dataset.familyRequest,status:"demo-requested",createdAt:new Date().toISOString()});
    const saved=state.write("supportRequests",next.slice(-50));
    document.getElementById("family-settings-feedback").textContent=saved?"Demo request recorded locally. It was not sent to a service.":"Could not save this request.";
  }));
  fetch("/Family/SubscriptionData",{cache:"no-store"}).then(r=>{if(!r.ok||r.redirected)throw Error();return r.json();}).then(d=>{
    status.textContent=d.paidAccess?"Active":d.current?.subscriptionStatus==="Pending"?"Pending":"No verified subscription";
    if(d.paidAccess && d.current?.subscriptionStatus==="Active"){
      const f=document.createElement("form");f.method="post";f.action="/Payments/CancelRenewal";
      for(const [k,v] of Object.entries({type:"Family",__RequestVerificationToken:$("family-plan-request").querySelector("input").value})){
        const i=document.createElement("input");i.type="hidden";i.name=k;i.value=v;f.append(i);
      }
      const b=document.createElement("button");b.textContent=window.NafasFamilyI18n?.getLanguage()==="ar"?"إلغاء التجديد":"Cancel renewal";f.append(b);status.after(f);
    }
    description.textContent="Free services remain available. Sharing requires current consent and verified subscription activation.";
    if(d.current) { const dates=document.createElement("p");dates.textContent=[d.current.validFrom,d.current.validTo,d.current.trialEndsAt].filter(Boolean).map(x=>new Date(x+"Z").toLocaleString()).join(" · ");if(dates.textContent)status.after(dates); }
    if(list){list.replaceChildren();if(!d.plans.length)list.textContent="No approved plans available";
      for(const p of d.plans){const row=document.createElement("p");row.textContent=p.planCode+" · "+p.price+" "+p.currencyCode+" · "+p.billingPeriodCode;const b=document.createElement("button");b.type="button";b.textContent=window.NafasFamilyI18n?.getLanguage()==="ar"?"تجهيز الدفع":"Prepare payment";b.onclick=()=>{const f=document.createElement("form");f.method="post";f.action="/Payments/Prepare";const token=$("family-plan-request").querySelector("input").value;for(const [k,v] of Object.entries({target:"Family",id:p.planId,__RequestVerificationToken:token})){const i=document.createElement("input");i.type="hidden";i.name=k;i.value=v;f.append(i);}document.body.append(f);f.submit();};row.append(b);list.append(row);}}
  }).catch(()=>{status.textContent="Subscription status unavailable";});
});
