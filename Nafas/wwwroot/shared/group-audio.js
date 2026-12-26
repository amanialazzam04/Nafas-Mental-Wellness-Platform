(() => {
  "use strict";
  LivekitClient.setLogLevel("silent");
  const root=document.documentElement, main=document.querySelector(".audio-room");
  const el=id=>document.getElementById(id), group=main.dataset.group;
  const token=document.querySelector('#security-token input[name="__RequestVerificationToken"]').value;
  const words={
    connected:["متصل","Connected"],connecting:["جارٍ الاتصال","Connecting"],reconnecting:["جارٍ إعادة الاتصال","Reconnecting"],
    disconnected:["غير متصل","Disconnected"],mute:["إيقاف الميكروفون","Turn microphone off"],unmute:["تشغيل الميكروفون","Turn microphone on"],
    raise:["رفع اليد","Raise hand"],lower:["خفض اليد","Lower hand"],on:["الميكروفون يعمل","Microphone on"],off:["الميكروفون متوقف","Microphone off"],
    hand:["اليد مرفوعة","Hand raised"],host:["المضيف","Host"],you:["أنت","You"],speaking:["يتحدث الآن","Speaking"],
    muteOne:["كتم","Mute"],remove:["إزالة","Remove"],failed:["تعذر تنفيذ العملية. حاول مجددًا.","The operation failed. Please try again."],
    denied:["تعذر استخدام الميكروفون. تحقق من الإذن والجهاز.","Microphone unavailable. Check permissions and device."],
    playback:["اضغط لتشغيل الصوت.","Select enable audio playback."],empty:["لا يوجد مشاركون متصلون.","No participants connected."],
    output:["اختيار مخرج الصوت غير مدعوم في هذا المتصفح.","Audio output selection is unavailable in this browser."],
    confirmRemove:["إزالة المشارك ومنعه من العودة لهذه الجلسة؟","Remove this participant and prevent rejoining this session?"],
    confirmEnd:["إنهاء غرفة الصوت للجميع؟","End the audio room for everyone?"],
    confirmLeave:["مغادرة غرفة الصوت؟","Leave the audio room?"],
    closed:["انتهى الاتصال. يمكنك العودة لغرفة الانتظار للتحقق من الصلاحية.","Disconnected. Return to the waiting room to recheck access."],
    removed:["أزالك الأخصائي من هذه الجلسة. لا يمكنك الانضمام إليها مجددًا.","The therapist removed you from this session. You cannot rejoin it."],
    request:["إعادة الانضمام","Rejoin"],partial:["لم تنجح كل عمليات الكتم.","Some mute operations failed."],
    removalUnconfirmed:["تعذر تأكيد الإزالة وإغلاق الغرفة. راجع حالة الجلسة في غرفة الانتظار قبل المتابعة.","Removal and room closure could not be confirmed. Check the session in the waiting room before continuing."],
    recoveryFailed:["تعذرت استعادة الاتصال. ارجع إلى غرفة الانتظار للتحقق من حالة الجلسة وصلاحية الدخول.","Connection recovery failed. Return to the waiting room to check session status and access."],
    unsupported:["لا توجد أجهزة متاحة أو لم يُمنح الإذن.","No devices available or permission was not granted."]
  };
  const tr=k=>(words[k]||[k,k])[root.lang==="ar"?0:1];
  let room=null, state=null, connection="disconnected", busy=false, hand=false, deadline=0, base=0, timer, polling, notice="", disposed=false, selectedInput="", selectedOutput="";
  function tell(k){notice=k;el("notice").textContent=k?tr(k):""}
  async function disconnectedNotice(){
    tell("closed");el("return-room").hidden=false;
    try{
      const r=await fetch("/Media/GroupState?groupId="+encodeURIComponent(group),{credentials:"same-origin",cache:"no-store"});
      if(r.status===403&&!r.redirected&&(await r.json()).reason==="removed"){
        tell("removed");el("return-room").hidden=true;
      }
    }catch{}
  }
  function lang(l){
    root.lang=l;root.dir=l==="ar"?"rtl":"ltr";el("language").textContent=l==="ar"?"English":"العربية";
    document.querySelectorAll("[data-ar][data-en]").forEach(n=>n.textContent=n.dataset[l]);
    if(notice)el("notice").textContent=tr(notice); render();
  }
  const langKey="nafas.languagePreference.v1";
  async function post(action,extra={}){
    const body=new URLSearchParams({groupId:group,__RequestVerificationToken:token,...extra});
    const r=await fetch("/Media/"+action,{method:"POST",body,credentials:"same-origin",cache:"no-store"});
    if(!r.ok||r.redirected)throw Error("request");return r;
  }
  async function refresh(){
    const r=await fetch("/Media/GroupState?groupId="+encodeURIComponent(group),{credentials:"same-origin",cache:"no-store"});
    if(!r.ok||r.redirected)throw Error("authorization");
    const s=await r.json();state=s;hand=s.members.find(x=>x.self)?.hand||false;
    deadline=Date.parse(s.endsAt);base=Date.parse(s.serverNow)-performance.now();render();return s;
  }
  function countdown(){
    const seconds=Math.max(0,Math.floor((deadline-(base+performance.now()))/1000));
    el("remaining").textContent=deadline?String(Math.floor(seconds/60)).padStart(2,"0")+":"+String(seconds%60).padStart(2,"0"):"—";
    if(deadline&&seconds===0&&room){stop(false)}
  }
  function render(){
    if(!el("connection"))return;
    el("connection").textContent=tr(connection);
    const active=connection==="connected"&&!busy;
    const mic=!!room?.localParticipant?.isMicrophoneEnabled;
    el("mic").textContent=tr(mic?"mute":"unmute");el("mic").disabled=!active;
    el("hand").textContent=tr(hand?"lower":"raise");el("hand").disabled=!active||!!state?.host;
    el("mute-all").hidden=!state?.host;el("end").hidden=!state?.host;
    el("mute-all").disabled=!active;el("end").disabled=!active;
    el("play").hidden=!room||room.canPlaybackAudio!==false;
    const host=el("host-card"), members=el("members");host.replaceChildren();members.replaceChildren();
    for(const m of state?.members||[]){
      const participant=m.self?room?.localParticipant:room?.remoteParticipants.get(m.key);
      const card=document.createElement("article");card.className="member-card"+(participant?.isSpeaking?" speaking":"");
      const avatar=document.createElement("div");avatar.className="avatar";avatar.textContent=Array.from(m.alias||"?")[0];
      const name=document.createElement("h3");name.textContent=m.alias+(m.self?" · "+tr("you"):"")+(m.host?" · "+tr("host"):"");
      const meta=document.createElement("p");meta.className="member-meta";
      meta.textContent=[tr(m.microphone?"on":"off"),m.hand?tr("hand"):"",participant?.isSpeaking?tr("speaking"):""].filter(Boolean).join(" · ");
      card.append(avatar,name,meta);
      if(state.host&&!m.host&&!m.self){
        for(const [label,action] of [["muteOne",()=>post("Mute",{key:m.key})],["remove",async()=>{
          if(!confirm(tr("confirmRemove")))return;
          try{
            await post("RemoveGroup",{key:m.key});
          }catch{
            // A failed response can follow a committed removal. Recheck through
            // the waiting room before allowing further room actions.
            await stop(false);tell("removalUnconfirmed");el("return-room").hidden=false;return;
          }
          await stop(false);
          location.assign(main.dataset.return+"&review=removal");
        }]]){
          const b=document.createElement("button");b.textContent=tr(label);b.disabled=!active;b.onclick=()=>run(action);card.append(b);
        }
      }
      (m.host?host:members).append(card);
    }
    if(!members.children.length){const p=document.createElement("p");p.textContent=tr("empty");members.append(p)}
  }
  async function run(fn){
    if(busy)return;busy=true;render();
    try{tell("");await fn();if(!disposed&&room&&connection==="connected")await refresh()}catch{tell("failed")}
    finally{busy=false;render()}
  }
  async function stop(navigate){
    disposed=true;clearInterval(polling);clearInterval(timer);
    const r=room;room=null;
    if(r){
      for(const p of r.localParticipant.trackPublications.values())p.track?.stop();
      try{await r.disconnect(true)}catch{}
    }
    el("audio-tracks").replaceChildren();state=null;connection="disconnected";render();
    if(navigate)location.assign(main.dataset.return);
  }
  async function connect(){
    if(disposed)return;
    connection="connecting";render();
    try{
      const response=await post("Join"), data=await response.json();
      const R=LivekitClient.RoomEvent;
      room=new LivekitClient.Room({adaptiveStream:false,dynacast:false});
      const r=room;
      r.on(R.TrackSubscribed,(track)=>{if(track.kind===LivekitClient.Track.Kind.Audio){const a=track.attach();a.autoplay=true;el("audio-tracks").append(a)}});
      r.on(R.TrackUnsubscribed,track=>track.detach().forEach(n=>n.remove()));
      for(const event of [R.ParticipantConnected,R.ParticipantDisconnected,R.TrackMuted,R.TrackUnmuted,R.ActiveSpeakersChanged,R.LocalTrackPublished,R.LocalTrackUnpublished])r.on(event,render);
      r.on(R.Reconnecting,async()=>{connection="reconnecting";render();try{await r.localParticipant.setMicrophoneEnabled(false)}catch{}});
      r.on(R.SignalReconnecting,async()=>{connection="reconnecting";render();try{await r.localParticipant.setMicrophoneEnabled(false)}catch{}});
      r.on(R.Reconnected,async()=>{try{await r.localParticipant.setMicrophoneEnabled(false);await refresh();connection="connected";render()}catch{await stop(false);tell("recoveryFailed");el("return-room").hidden=false}});
      r.on(R.Disconnected,async()=>{if(disposed)return;await stop(false);await disconnectedNotice()});
      await r.connect(data.url,data.token,{autoSubscribe:true});
      // No local capture is started during connection or recovery.
      await refresh();connection="connected";render();if(!r.canPlaybackAudio)tell("playback");
        timer=setInterval(countdown,500);polling=setInterval(async()=>{if(connection!=="connected")return;try{await refresh()}catch{await stop(false);await disconnectedNotice()}},2000);
    }catch{await stop(false);tell("closed");el("return-room").hidden=false}
  }
  el("mic").onclick=()=>run(async()=>{if(!room||connection!=="connected")return;
    try{await room.localParticipant.setMicrophoneEnabled(!room.localParticipant.isMicrophoneEnabled,selectedInput?{deviceId:selectedInput}:undefined)}
    catch{tell("denied")}});
  el("hand").onclick=()=>run(()=>post("Hand",{raised:String(!hand)}));
  el("mute-all").onclick=()=>run(async()=>{
    const list=(state?.members||[]).filter(m=>!m.host&&!m.self);let failed=false;
    for(const m of list){try{await post("Mute",{key:m.key})}catch{failed=true}}
    if(failed)tell("partial");
  });
  el("end").onclick=()=>{if(confirm(tr("confirmEnd")))run(async()=>{await post("EndGroup");await stop(false);location.assign("/Therapist/GroupSessions")})};
  el("leave").onclick=()=>{if(confirm(tr("confirmLeave")))stop(true)};
  el("play").onclick=()=>run(async()=>{await room?.startAudio();tell("")});
  async function devices(){
    const input=el("input-device"),output=el("output-device");
    const supported=typeof HTMLMediaElement.prototype.setSinkId==="function";
    el("output-label").hidden=!supported;el("output-note").textContent=supported?"":tr("output");
    try{
      const list=await navigator.mediaDevices.enumerateDevices();
      for(const [select,kind] of [[input,"audioinput"],[output,"audiooutput"]]){
        select.replaceChildren();let i=0;
        for(const d of list.filter(x=>x.kind===kind)){const o=document.createElement("option");o.value=d.deviceId;o.textContent=d.label||kind+" "+(++i);select.append(o)}
      }
      if(!input.options.length)tell("unsupported");
    }catch{tell("unsupported")}
  }
  el("settings").onclick=async()=>{el("device-settings").hidden=!el("device-settings").hidden;if(!el("device-settings").hidden)await devices()};
  el("input-device").onchange=()=>run(async()=>{selectedInput=el("input-device").value;if(room?.localParticipant.isMicrophoneEnabled)await room.switchActiveDevice("audioinput",selectedInput)});
  el("output-device").onchange=()=>run(async()=>{selectedOutput=el("output-device").value;
    for(const a of el("audio-tracks").querySelectorAll("audio"))if(a.setSinkId)await a.setSinkId(selectedOutput);
  });
  window.addEventListener("pagehide",()=>{disposed=true;for(const p of room?.localParticipant?.trackPublications?.values()||[])p.track?.stop();room?.disconnect(true)});
  try {const saved=localStorage.getItem(langKey);if(saved==="ar"||saved==="en")lang(saved)}catch{}
  el("language").onclick=()=>{const l=root.lang==="ar"?"en":"ar";lang(l);try{localStorage.setItem(langKey,l)}catch{}};
  render();connect();
})();
