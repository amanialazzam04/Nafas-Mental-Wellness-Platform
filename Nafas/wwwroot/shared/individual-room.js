(() => {
  "use strict";
  LivekitClient.setLogLevel("silent");
  const root=document.documentElement, main=document.querySelector(".individual-room");
  const el=id=>document.getElementById(id), session=main.dataset.session;
  const csrf=document.querySelector("#security-token input").value;
  const words={
    connected:["متصل","Connected"], connecting:["جارٍ الاتصال","Connecting"],
    reconnecting:["جارٍ إعادة الاتصال","Reconnecting"], disconnected:["غير متصل","Disconnected"],
    micOn:["تشغيل الميكروفون","Turn microphone on"], micOff:["إيقاف الميكروفون","Turn microphone off"],
    camOn:["تشغيل الكاميرا","Turn camera on"], camOff:["إيقاف الكاميرا","Turn camera off"],
    on:["يعمل","On"], off:["متوقف","Off"], mic:["الميكروفون","Microphone"], cam:["الكاميرا","Camera"],
    waiting:["تعذر الاتصال أو انتهت صلاحية الغرفة. ارجع لغرفة الانتظار للتحقق.","Connection unavailable or access expired. Return to the waiting room to check."],
    denied:["تعذر استخدام الجهاز. تحقق من الإذن واتصال الجهاز.","Device unavailable. Check permissions and connection."],
    output:["اختيار مخرج الصوت غير مدعوم في هذا المتصفح.","Audio output selection is unavailable in this browser."],
    playback:["اضغط تشغيل الصوت لسماع الطرف الآخر.","Enable audio playback to hear the other participant."],
    leave:["مغادرة الجلسة؟ سيبقى الموعد قائمًا.","Leave the session? The appointment remains unchanged."],
    end:["إنهاء غرفة الاستشارة للطرفين؟","End the consultation room for both participants?"],
    failed:["تعذر تنفيذ العملية. تحقق من حالة الجلسة.","Operation failed. Check the session status."],
    enlarge:["تكبير الفيديو","Enlarge video"], restore:["إعادة الحجم","Restore size"],
    devices:["لا تتوفر أجهزة للاختيار دون إذن مناسب.","No devices available for selection without permission."]
  };
  const tr=k=>words[k][root.lang==="ar"?0:1];
  let room=null, status="disconnected", disposed=false, busy=false, deadline=0, base=0;
  let timer, poll, notice="", enlarged=false, selected={audioinput:"",videoinput:"",audiooutput:""};
  function tell(key){notice=key;el("notice").textContent=key?tr(key):""}
  function language(lang){
    root.lang=lang;root.dir=lang==="ar"?"rtl":"ltr";
    document.querySelectorAll("[data-ar][data-en]").forEach(n=>n.textContent=n.dataset[lang]);
    el("language").textContent=lang==="ar"?"English":"العربية";
    render(); if(notice)tell(notice);
  }
  const langKey="nafas.languagePreference.v1";
  try{const l=localStorage.getItem(langKey);if(l==="ar"||l==="en")language(l)}catch{}
  el("language").onclick=()=>{const l=root.lang==="ar"?"en":"ar";language(l);try{localStorage.setItem(langKey,l)}catch{}};
  async function request(action){
    const r=await fetch("/Media/"+action,{method:"POST",credentials:"same-origin",cache:"no-store",
      body:new URLSearchParams({sessionId:session,__RequestVerificationToken:csrf})});
    if(!r.ok||r.redirected)throw Error("authorization");return r;
  }
  async function verify(){
    const r=await fetch("/Media/IndividualState?sessionId="+encodeURIComponent(session),{credentials:"same-origin",cache:"no-store"});
    if(!r.ok||r.redirected)throw Error("authorization");
    const s=await r.json();deadline=Date.parse(s.endsAt);base=Date.parse(s.serverNow)-performance.now();
  }
  function render(){
    el("connection").textContent=tr(status);
    const active=status==="connected"&&!busy;
    const p=room?.localParticipant;
    el("mic").textContent=tr(p?.isMicrophoneEnabled?"micOff":"micOn");
    el("camera").textContent=tr(p?.isCameraEnabled?"camOff":"camOn");
    el("mic").disabled=el("camera").disabled=!active;
    if(el("end"))el("end").disabled=!active;
    el("enlarge").textContent=tr(enlarged?"restore":"enlarge");
    const meta=(mic,cam)=>tr("mic")+": "+tr(mic?"on":"off")+" · "+tr("cam")+": "+tr(cam?"on":"off");
    el("local-status").textContent=meta(p?.isMicrophoneEnabled,p?.isCameraEnabled);
    const remote=room?.remoteParticipants?.values().next().value;
    el("remote-name").textContent=remote?.name||el("remote-name").dataset[root.lang];
    el("remote-status").textContent=remote?meta(remote.isMicrophoneEnabled,remote.isCameraEnabled):tr("disconnected");
    el("local-name").textContent=p?.name||el("local-name").dataset[root.lang];
    el("play").hidden=!room||room.canPlaybackAudio!==false;
  }
  function showTrack(track,local){
    if(track.kind===LivekitClient.Track.Kind.Audio&&!local){
      const node=track.attach();node.autoplay=true;el("audio-tracks").append(node);
    }else if(track.kind===LivekitClient.Track.Kind.Video){
      const slot=el(local?"local-video":"remote-video");
      let node=slot.querySelector("video");
      if(!node){node=document.createElement("video");node.playsInline=true;node.muted=local;slot.append(node)}
      track.attach(node);
      el(local?"local-placeholder":"remote-placeholder").hidden=true;
    }
  }
  function hideTrack(track,local){
    track.detach().forEach(n=>n.remove());
    if(track.kind===LivekitClient.Track.Kind.Video)el(local?"local-placeholder":"remote-placeholder").hidden=false;
  }
  async function disableCapture(){
    if(!room)return;
    for(const p of room.localParticipant.trackPublications.values()){
      if(p.track){hideTrack(p.track,true);p.track.stop()}
    }
    try{await room.localParticipant.setMicrophoneEnabled(false)}catch{}
    try{await room.localParticipant.setCameraEnabled(false)}catch{}
  }
  async function stop(navigate){
    disposed=true;clearInterval(timer);clearInterval(poll);
    const r=room; if(r){await disableCapture();await r.disconnect(true)}
    room=null;status="disconnected";el("audio-tracks").replaceChildren();
    for(const side of ["local","remote"]){
      el(side+"-video").querySelectorAll("video").forEach(n=>n.remove());el(side+"-placeholder").hidden=false;
    }
    if(enlarged)toggleEnlarge(false);
    render();el("return-room").hidden=false;if(navigate)location.assign(main.dataset.return);
  }
  async function action(fn){
    if(busy)return;busy=true;render();tell("");
    try{await fn()}catch{tell("failed")}finally{busy=false;render()}
  }
  async function connect(){
    status="connecting";render();
    try{
      await verify();
      const data=await (await request("Join")).json();
      // Reconnect only through a fresh server authorization. Do not let the SDK
      // automatically republish capture or reuse a previously issued token.
      const r=room=new LivekitClient.Room({adaptiveStream:false,dynacast:false,
        reconnectPolicy:{nextRetryDelayInMs:()=>null}});
      const R=LivekitClient.RoomEvent;
      r.on(R.TrackSubscribed,t=>{showTrack(t,false);render()});
      r.on(R.TrackUnsubscribed,t=>{hideTrack(t,false);render()});
      r.on(R.LocalTrackPublished,p=>{if(p.track)showTrack(p.track,true);render()});
      r.on(R.LocalTrackUnpublished,p=>{if(p.track)hideTrack(p.track,true);render()});
      r.on(R.TrackMuted,(pub,p)=>{if(pub.track&&pub.kind===LivekitClient.Track.Kind.Video)hideTrack(pub.track,p===r.localParticipant);render()});
      r.on(R.TrackUnmuted,(pub,p)=>{if(pub.track&&pub.kind===LivekitClient.Track.Kind.Video)showTrack(pub.track,p===r.localParticipant);render()});
      for(const e of [R.ParticipantConnected,R.ParticipantDisconnected])r.on(e,render);
      const reconnect=()=>{status="reconnecting";render();void disableCapture()};
      r.on(R.Reconnecting,reconnect);r.on(R.SignalReconnecting,reconnect);
      r.on(R.Reconnected,async()=>{try{await disableCapture();await verify();status="connected";render()}catch{await stop(false);tell("waiting")}});
      r.on(R.Disconnected,()=>{if(!disposed && room===r){void stop(false).then(()=>{tell("waiting");el("reconnect").hidden=false})}});
      await r.connect(data.url,data.token,{autoSubscribe:true});
      await verify();status="connected";render();if(!r.canPlaybackAudio)tell("playback");
      timer=setInterval(()=>{
        const seconds=Math.max(0,Math.ceil((deadline-base-performance.now())/1000));
        el("remaining").textContent=String(Math.floor(seconds/60)).padStart(2,"0")+":"+String(seconds%60).padStart(2,"0");
        if(!seconds&&!disposed)void stop(false).then(()=>tell("waiting"));
      },500);
      poll=setInterval(async()=>{if(disposed)return;try{await verify()}catch{await stop(false);tell("waiting")}},2000);
    }catch{await stop(false);tell("waiting");el("reconnect").hidden=false}
  }
  el("reconnect").onclick=()=>{el("reconnect").hidden=true;el("return-room").hidden=true;disposed=false;void connect()};
  el("mic").onclick=()=>action(async()=>{
    if(status!=="connected")return;
    try{await room.localParticipant.setMicrophoneEnabled(!room.localParticipant.isMicrophoneEnabled,
      selected.audioinput?{deviceId:selected.audioinput}:undefined)}catch{tell("denied")}
  });
  el("camera").onclick=()=>action(async()=>{
    if(status!=="connected")return;
    try{
      const p=room.localParticipant, enabled=!p.isCameraEnabled;
      const pub=await p.setCameraEnabled(enabled,selected.videoinput?{deviceId:selected.videoinput}:undefined);
      if(!enabled&&pub?.track){hideTrack(pub.track,true);pub.track.stop();await p.unpublishTrack(pub.track,true)}
    }catch{tell("denied")}
  });
  function toggleEnlarge(value){
    enlarged=value;el("remote-video").classList.toggle("enlarged",value);main.classList.toggle("enlarging",value);
    el("enlarge").textContent=tr(value?"restore":"enlarge");
  }
  el("enlarge").onclick=()=>toggleEnlarge(!enlarged);
  document.addEventListener("keydown",e=>{if(e.key==="Escape"&&enlarged)toggleEnlarge(false)});
  el("leave").onclick=()=>{if(confirm(tr("leave")))void stop(true)};
  if(el("end"))el("end").onclick=()=>{if(confirm(tr("end")))action(async()=>{await request("End");await stop(true)})};
  el("play").onclick=()=>action(async()=>{await room?.startAudio();tell("")});
  async function devices(){
    const supported=typeof HTMLMediaElement.prototype.setSinkId==="function";
    el("output-label").hidden=!supported;el("device-note").textContent=supported?"":tr("output");
    try{
      const list=await navigator.mediaDevices.enumerateDevices();
      for(const [id,kind] of [["audio-input","audioinput"],["video-input","videoinput"],["audio-output","audiooutput"]]){
        const select=el(id);select.replaceChildren();let i=0;
        for(const d of list.filter(d=>d.kind===kind)){const o=document.createElement("option");o.value=d.deviceId;o.textContent=d.label||kind+" "+(++i);select.append(o)}
        if(selected[kind])select.value=selected[kind];
        select.onchange=()=>action(async()=>{
          selected[kind]=select.value;
          if(kind==="audiooutput"){if(supported&&room)await room.switchActiveDevice(kind,select.value)}
          else if(room&&((kind==="audioinput"&&room.localParticipant.isMicrophoneEnabled)||
            (kind==="videoinput"&&room.localParticipant.isCameraEnabled)))await room.switchActiveDevice(kind,select.value);
        });
      }
    }catch{tell("devices")}
  }
  el("settings").onclick=()=>{el("device-settings").hidden=!el("device-settings").hidden;if(!el("device-settings").hidden)void devices()};
  window.addEventListener("pagehide",()=>{
    disposed=true;clearInterval(timer);clearInterval(poll);
    for(const p of room?.localParticipant?.trackPublications?.values()||[])p.track?.stop();
    void room?.disconnect(true);
  });
  void connect();
})();
