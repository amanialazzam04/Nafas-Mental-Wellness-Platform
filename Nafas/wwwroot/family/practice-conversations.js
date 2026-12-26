"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const page=document.querySelector(".pc-page"), data=window.NafasPracticeScenarios, domain=window.NafasPracticeDomain;
  if(!page||!data||!domain)return;
  const {scenarios,categories}=data, $=id=>document.getElementById(id);
  const copy={
    pageTitle:["Practice Conversations","تدريب المحادثات"],eyebrow:["Build supportive skills","طوّر مهارات الدعم"],hero:["Every conversation is a chance to connect.","كل حوار فرصة للتواصل."],
    description:["Explore everyday situations and practise thoughtful, respectful ways to support someone you care about.","استكشف مواقف يومية وتدرّب على طرق متفهّمة ومحترمة لدعم من تحب."],
    heroAlt:["Two people sharing a supportive conversation","شخصان يتبادلان حوارًا داعمًا"],browse:["Explore scenarios","استكشف السيناريوهات"],
    journeyKicker:["Your learning","تعلّمك"],journey:["Your practice journey","رحلتك في التدريب"],progressLabel:["Scenarios explored","السيناريوهات المستكشفة"],
    progress:["{n} of 7 scenarios explored","تم استكشاف {n} من 7 سيناريوهات"],continue:["Continue practice","تابع التدريب"],review:["Review scenarios","راجع السيناريوهات"],
    complete:["You have explored all seven scenarios. Revisit any of them at your own pace.","استكشفت السيناريوهات السبعة. يمكنك العودة إلى أي منها في الوقت الذي يناسبك."],
    libraryKicker:["Practice library","مكتبة التدريب"],library:["Explore scenarios","استكشف السيناريوهات"],libraryDesc:["Choose a situation and consider how you might respond.","اختر موقفًا وفكّر في الطريقة التي قد تستجيب بها."],
    historyKicker:["Your learning record","سجل تعلّمك"],history:["Practice history","سجل التدريب"],
    storageNote:["Completed attempts are saved to this account. Conversation text is not saved.","تُحفظ المحاولات المكتملة لهذا الحساب دون حفظ نص المحادثة."],
    empty:["No practice attempts yet.","لا توجد محاولات تدريب بعد."],emptyNote:["Start a scenario to build your practice history.","ابدأ سيناريو ليظهر سجل تدريبك."],
    start:["Start practice","ابدأ التدريب"],again:["Practice again","تدرّب مجددًا"],explored:["Explored","تم الاستكشاف"],notYet:["Not yet explored","لم يُستكشف بعد"],
    safety:["Educational simulation only. It does not replace qualified professional care, assess mental health or monitor conversations. If someone may be in immediate danger, contact local emergency services or go to the nearest emergency department.","محاكاة تعليمية فقط. لا تحل محل الرعاية المهنية المؤهلة ولا تقيّم الصحة النفسية أو تراقب المحادثات. إذا كان شخص في خطر فوري فاتصل بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ."],
    safetyLink:["Safety & Crisis Guidance","إرشادات السلامة والأزمات"],back:["Back to scenarios","العودة إلى السيناريوهات"],
    simulation:["Predefined educational simulation · fictional participant","محاكاة تعليمية معدّة مسبقًا · مشارك خيالي"],
    participant:["Fictional participant","المشارك الخيالي"],choose:["Choose your response","اختر ردك"],
    feedback:["Educational feedback","ملاحظات تعليمية"],retry:["Retry scenario","أعد السيناريو"],next:["Next scenario","السيناريو التالي"],
    takeaway:["Communication takeaway","خلاصة التواصل"],free:["Free practice","تدريب حر"],
    freeHint:["Write what you might say. The exercise provides general guidance without analysing your text. Avoid names and private details.","اكتب ما قد تقوله. يقدم التمرين إرشادًا عامًا دون تحليل نصك. تجنب الأسماء والتفاصيل الخاصة."],
    freeShow:["Show learning guidance","اعرض إرشاد التعلّم"],freeRestart:["Restart free practice","أعد التدريب الحر"],
    guided:["Guided","موجّه"],freeMethod:["Free practice","تدريب حر"],attempt:["Attempt","محاولة"],
    safetyRoute:["Open Safety & Crisis Guidance","افتح إرشادات السلامة والأزمات"]
  };
  const descriptions=[
    ["Listen without diagnosing and offer realistic support.","استمع دون تشخيص واعرض دعمًا واقعيًا."],
    ["Respect growing independence during a short check-in.","احترم استقلالية المراهق خلال حديث قصير."],
    ["Stay present when someone prefers listening to advice.","ابقَ حاضرًا عندما يفضّل الشخص الاستماع على النصيحة."],
    ["Protect privacy and ask before involving others.","احمِ الخصوصية واستأذن قبل إشراك الآخرين."],
    ["Practise responding to an immediate safety concern.","تدرّب على الاستجابة لقلق فوري بشأن السلامة."],
    ["Acknowledge worry and offer one manageable step.","اعترف بالقلق واعرض خطوة بسيطة."],
    ["Encourage qualified support while leaving the choice open.","شجّع الدعم المختص مع ترك القرار للشخص."]
  ];
  const images=["depression","teen","listening","boundaries","safety","anxiety","professional"];
  let lang="ar", active=null, selected=null, completed=[], sessions=[], historyRows=[];
  const api=window.NafasFamilyPersistence;
  let attemptIds={};
  async function load(){
    const data=await api.load();
    completed=data.progress.filter(x=>x.itemType===2&&categories.includes(x.itemKey)).map(x=>categories.indexOf(x.itemKey))
      .filter(i=>i>=0&&i<scenarios.length);
    sessions=data.attempts.filter(x=>categories.includes(x.itemKey)).map(x=>({
      id:x.clientRequestId,category:x.itemKey,scenarioIndex:categories.indexOf(x.itemKey),
      method:x.mode===1?"guided":"free",createdAt:x.startedAtUtc+"Z"
    }));
    historyRows=[];
  }
  function saveAttempt(index,mode,complete){
    const key=String(mode);
    if(!attemptIds[key]) { attemptIds[key]=crypto.randomUUID(); history.replaceState({...history.state,nafasPracticeIds:attemptIds},""); }
    return api.post("SaveFamilyPractice",{itemKey:categories[index],requestId:attemptIds[key],mode,complete:String(complete)});
  }
  const tr=v=>v[lang==="ar"?1:0], t=k=>tr(copy[k]);
  const el=(tag,cls,txt)=>{const n=document.createElement(tag);if(cls)n.className=cls;if(txt!==undefined)n.textContent=txt;return n;};
  function icon(name,cls="pc-icon"){
    const ns="http://www.w3.org/2000/svg",svg=document.createElementNS(ns,"svg"),use=document.createElementNS(ns,"use");
    svg.setAttribute("class",cls);svg.setAttribute("aria-hidden","true");use.setAttribute("href","#pc-"+name);svg.append(use);return svg;
  }
  function button(label,cls,fn){const n=el("button",cls,label);n.type="button";n.addEventListener("click",fn);return n;}
  function indexOf(row){return Number.isInteger(row.scenarioIndex)&&row.scenarioIndex>=0&&row.scenarioIndex<7?row.scenarioIndex:categories.indexOf(row.category);}
  async function record(index,method){
    try {
      await saveAttempt(index,method==="guided"?1:2,true);
      await load();renderProgress();renderHistory();return true;
    } catch (_) { api.message();return false; }
  }
  function renderProgress(){
    $("pc-progress-text").textContent=t("progress").replace("{n}",String(completed.length))+(completed.length===7?" · "+t("complete"):"");
    const bar=page.querySelector(".pc-progress");bar.setAttribute("aria-valuenow",String(completed.length));bar.setAttribute("aria-valuetext",t("progress").replace("{n}",String(completed.length)));
    bar.firstElementChild.style.width=(completed.length/7*100)+"%";
    $("pc-continue").textContent=t(completed.length===7?"review":"continue");
  }
  function renderCards(){
    const root=$("pc-cards");root.replaceChildren();
    scenarios.forEach((s,i)=>{
      const card=el("article","pc-card"),img=el("img","pc-card-image");img.src="/family/assets/practice/"+images[i]+".jpg";img.alt="";img.loading=i<3?"eager":"lazy";img.width=720;img.height=480;
      const body=el("div","pc-card-body");body.append(el("h3","",s[lang].title),el("p","",tr(descriptions[i])),el("span","pc-state",t(completed.includes(i)?"explored":"notYet")),
        button(t(completed.includes(i)?"again":"start"),"pc-secondary",()=>open(i)));
      card.append(img,body);root.append(card);
    });
  }
  function renderHistory(){
    const root=$("pc-history");root.replaceChildren();
    if(!sessions.length&&!historyRows.length){
      const empty=el("div","pc-empty"),text=el("div","");text.append(el("strong","",t("empty")),el("p","",t("emptyNote")));
      empty.append(icon("clock"),text,button(t("start"),"pc-primary",()=>open(nextIndex())));root.append(empty);return;
    }
    const rows=sessions.length?sessions.slice().reverse().slice(0,20):historyRows.slice().reverse().map(r=>({category:r.category,createdAt:r.lastPracticedAt,method:r.methods?.[0]}));
    rows.forEach(row=>{
      const i=indexOf(row);if(i<0)return;
      const line=el("article","pc-history-row"),text=el("div","");
      const date=new Date(row.createdAt),dateText=Number.isNaN(date.getTime())?"":date.toLocaleString(lang==="ar"?"ar-JO":"en",{dateStyle:"medium",timeStyle:"short"});
      text.append(el("strong","",scenarios[i][lang].title),el("p","",[dateText,t(row.method==="free"?"freeMethod":"guided")].filter(Boolean).join(" · ")));
      if(row.response){
        const details=el("details",""),summary=el("summary","",t("attempt"));
        details.append(summary,el("p","",row.response),el("p","",row.feedback||""));text.append(details);
      }
      line.append(text,button(t("again"),"pc-secondary",()=>open(i)));root.append(line);
    });
  }
  function nextIndex(){const i=scenarios.findIndex((_,n)=>!completed.includes(n));return i<0?0:i;}
  function setUrl(i,replace=false){
    const url=new URL(location.href);if(i===null)url.searchParams.delete("scenario");else url.searchParams.set("scenario",String(i));
    if(url.href!==location.href)history[replace?"replaceState":"pushState"]({}, "", url);
  }
  function open(i,update=true,replace=false){
    if(i<0||i>=7)return;active=i;selected=null;attemptIds=update?{}:(history.state?.nafasPracticeIds||{});page.dataset.mode="room";$("pc-room").hidden=false;
    if(update)setUrl(i,replace);void saveAttempt(i,1,false).catch(()=>api.message());renderRoom();focusRoom();
  }
  function focusRoom(){const title=$("pc-room-title");if(title){title.tabIndex=-1;title.focus({preventScroll:true});}page.scrollIntoView({block:"start",behavior:"auto"});}
  function library(update=true){
    active=null;selected=null;page.dataset.mode="library";$("pc-room").hidden=true;$("pc-room").replaceChildren();
    if(update)setUrl(null);renderCards();renderProgress();renderHistory();
    $("pc-library-title").tabIndex=-1;$("pc-library-title").focus({preventScroll:true});$("pc-library").scrollIntoView({block:"start"});
  }
  function renderRoom(){
    if(active===null)return;
    const root=$("pc-room"),s=scenarios[active][lang];root.replaceChildren();
    root.append(button(t("back"),"pc-secondary",()=>library()));
    const header=el("header","pc-room-header"),title=el("h2","",s.title);title.id="pc-room-title";
    header.append(el("p","pc-kicker",s.topic),title,el("p","pc-muted",t("simulation")));root.append(header);
    const bubble=el("div","pc-bubble");bubble.append(el("strong","",t("participant")),el("p","",s.situation));root.append(bubble);
    const choices=el("fieldset","pc-choices"),legend=el("legend","",t("choose"));choices.append(legend);
    s.choices.forEach((choice,i)=>{
      const label=el("label","pc-choice"),input=el("input","");input.type="radio";input.name="pc-response";input.value=String(i);input.checked=selected===i;
      input.addEventListener("change",async ()=>{selected=i;if(await record(active,"guided"))renderFeedback();});
      label.append(input,el("span","",choice.text));choices.append(label);
    });
    root.append(choices);
    const feedback=el("div","pc-feedback");feedback.id="pc-feedback";feedback.setAttribute("role","status");root.append(feedback);
    const actions=el("div","pc-actions");actions.id="pc-actions";root.append(actions);
    const free=el("details","pc-free");free.append(el("summary","",t("free")));
    const form=el("form",""),hint=el("p","pc-muted",t("freeHint")),input=el("textarea","");input.maxLength=800;input.required=true;input.setAttribute("aria-label",t("free"));
    const submit=el("button","pc-primary",t("freeShow"));submit.type="submit";form.append(hint,input,submit);
    free.addEventListener("toggle",()=>{if(free.open&&!attemptIds["2"])void saveAttempt(active,2,false).catch(()=>api.message());});
    form.addEventListener("submit",async e=>{
      e.preventDefault();const response=input.value.trim(),result=domain.freeFeedback(response,lang);if(result.error)return;
      submit.disabled=true;if(!await record(active,"free")){submit.disabled=false;return;}input.disabled=true;
      const resultNode=el("p","pc-feedback",result.message);resultNode.setAttribute("role","status");
      const restart=button(t("freeRestart"),"pc-secondary",()=>{delete attemptIds["2"];history.replaceState({...history.state,nafasPracticeIds:attemptIds},"");form.reset();input.disabled=submit.disabled=false;resultNode.remove();restart.remove();input.focus();});
      form.append(resultNode,restart);
    });
    free.append(form);root.append(free);
    if(active===4){const link=el("a","pc-link",t("safetyRoute"));link.href="/Family/HelpSafety";root.append(link);}
    renderFeedback();
  }
  function renderFeedback(){
    const box=$("pc-feedback"),actions=$("pc-actions");if(!box||!actions)return;
    box.replaceChildren();actions.replaceChildren();box.hidden=selected===null;actions.hidden=selected===null;
    if(selected===null)return;
    const choice=scenarios[active][lang].choices[selected];
    box.append(el("h3","",t("feedback")),el("p","",choice.feedback));
    if(!choice.helpful){
      const takeaway=el("details",""),summary=el("summary","",t("takeaway"));
      takeaway.append(summary,el("p","",scenarios[active][lang].choices.find(c=>c.helpful).feedback));box.append(takeaway);
    }
    actions.append(button(t("retry"),"pc-secondary",()=>{selected=null;attemptIds={};history.replaceState({...history.state,nafasPracticeIds:attemptIds},"");void saveAttempt(active,1,false).catch(()=>api.message());renderRoom();$("pc-room").querySelector("input[type=radio]")?.focus();}),
      button(t(active===6?"back":"next"),"pc-primary",()=>active===6?library():open(active+1,true,true)));
  }
  function render(){
    lang=window.NafasFamilyI18n?.getLanguage()==="ar"?"ar":"en";
    page.setAttribute("aria-label",t("pageTitle"));document.title=t("pageTitle")+" | Nafas";
    page.querySelectorAll("[data-pc]").forEach(n=>n.textContent=t(n.dataset.pc));
    page.querySelectorAll("[data-pc-aria]").forEach(n=>n.setAttribute("aria-label",t(n.dataset.pcAria)));
    renderProgress();renderCards();renderHistory();if(active!==null)renderRoom();
  }
  function route(){
    const value=new URL(location.href).searchParams.get("scenario");
    if(value!==null&&/^[0-6]$/.test(value))open(Number(value),false);
    else {active=null;selected=null;page.dataset.mode="library";$("pc-room").hidden=true;$("pc-room").replaceChildren();render();}
  }
  $("pc-continue").addEventListener("click",()=>completed.length===7?$("pc-library").scrollIntoView():open(nextIndex()));
  window.addEventListener("nafas:language-change",render);
  window.addEventListener("popstate",route);
  page.inert=true;
  void load().then(()=>{render();route();}).catch(()=>api.message()).finally(()=>{page.inert=false;});
});

