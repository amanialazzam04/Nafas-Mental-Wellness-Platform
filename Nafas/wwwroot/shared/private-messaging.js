"use strict";
document.addEventListener("DOMContentLoaded",()=>{
 const root=document.querySelector("[data-message-controller]"),select=document.getElementById("private-assignment"),form=document.getElementById("private-message-form");
 if(!root||!select||!form)return;
 const list=document.getElementById("private-message-list"),feedback=document.getElementById("private-message-feedback"),base="/"+root.dataset.messageController+"/";
 const ar=()=>document.documentElement.lang==="ar" || document.documentElement.dir==="rtl";
 const label=(en,arabic)=>ar()?arabic:en;
 function renderReport(m,p){
  if(String(m.senderUserId)===root.dataset.userId || !Number.isSafeInteger(m.messageId) || m.messageId<=0)return;
  const details=document.createElement("details"),summary=document.createElement("summary"),report=document.createElement("form");
  summary.textContent=label("Report this message","الإبلاغ عن هذه الرسالة");details.append(summary);
  const reason=document.createElement("textarea");reason.required=true;reason.maxLength=1000;reason.setAttribute("aria-label",label("Reason","سبب البلاغ"));reason.placeholder=label("Reason","سبب البلاغ");report.append(reason);
  const consent=document.createElement("input");consent.type="checkbox";consent.required=true;
  const l=document.createElement("label");l.append(consent,document.createTextNode(label(" I confirm authorized moderators may review this specific message."," أوافق على أن يراجع المشرفون المخولون هذه الرسالة المحددة.")));report.append(l);
  const button=document.createElement("button");button.type="submit";button.textContent=label("Submit report","إرسال البلاغ");report.append(button);
  report.onsubmit=async e=>{e.preventDefault();button.disabled=true;
   try{const data=new FormData(form);data.delete("message");data.set("messageId",String(m.messageId));data.set("reason",reason.value);data.set("confirmed",String(consent.checked));
    const r=await fetch("/Shared/ReportMessage",{method:"POST",body:data});if(!r.ok||r.redirected)throw Error();
    details.replaceChildren(document.createTextNode(label("Report submitted.","تم إرسال البلاغ.")));
   }catch{feedback.textContent=label("Report could not be submitted.","تعذر إرسال البلاغ.");button.disabled=false;}
  };details.append(report);p.append(details);
 }
 async function load(){
  const r=await fetch(base+"PrivateMessages?assignmentId="+encodeURIComponent(select.value),{cache:"no-store"});
  if(!r.ok||r.redirected)throw Error();list.replaceChildren();
  const receipts=await fetch("/PrivateReceipts/List?assignmentId="+encodeURIComponent(select.value),{cache:"no-store"});
  const read=new Set(receipts.ok&&!receipts.redirected?await receipts.json():[]);
  for(const m of await r.json()){
   const item=document.createElement("div"),p=document.createElement("p");p.textContent=m.messageText;item.append(p);
   if(String(m.senderUserId)===root.dataset.userId){
    const status=document.createElement("small");status.textContent=read.has(m.messageId)?label("Read","مقروءة"):label("Sent","أُرسلت");item.append(status);
   }else{
    if(!read.has(m.messageId)){const button=document.createElement("button");button.type="button";button.textContent=label("Mark as read","تحديد كمقروءة");
     button.onclick=async()=>{const data=new FormData(form);data.delete("message");data.set("assignmentId",select.value);data.set("messageId",String(m.messageId));
      const response=await fetch("/PrivateReceipts/Read",{method:"POST",body:data});if(response.ok&&!response.redirected)await load();};item.append(button);}
    renderReport(m,item);
   }list.append(item);
  }
  form.querySelector("button").disabled=select.selectedOptions[0].dataset.status!=="Active";
 }
 select.onchange=()=>load().catch(()=>feedback.textContent=label("Unavailable","غير متاح"));
 form.onsubmit=async e=>{e.preventDefault();const data=new FormData(form);data.set("assignmentId",select.value);
  try{const r=await fetch(base+"SendPrivateMessage",{method:"POST",body:data});if(!r.ok||r.redirected)throw Error();form.querySelector("textarea").value="";await load();}
  catch{feedback.textContent=label("Message could not be sent.","تعذر إرسال الرسالة.");}
 };
 load().catch(()=>feedback.textContent=label("Unavailable","غير متاح"));
});
