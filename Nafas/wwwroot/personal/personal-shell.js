"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const body=document.body, sidebar=document.getElementById("personal-sidebar");
  const toggle=document.querySelector("[data-personal-nav-toggle]");
  const close=document.querySelector("[data-personal-nav-close]");
  const backdrop=document.querySelector(".personal-nav-backdrop");
  if(!sidebar||!toggle||!backdrop)return;
  const mobile=matchMedia("(max-width: 1024px)");
  let collapsed=false, open=false;
  try{collapsed=localStorage.getItem("nafas.personalNavCollapsed.v1")==="true";}catch(_){}
  const label=key=>window.NafasPersonalI18n?.t(key)||key;
  function apply(){
    const small=mobile.matches;
    body.classList.toggle("nav-collapsed",!small&&collapsed);
    body.classList.toggle("nav-open",small&&open);
    sidebar.inert=small&&!open;
    backdrop.hidden=!(small&&open);
    toggle.setAttribute("aria-expanded",String(small?open:!collapsed));
    toggle.setAttribute("aria-label",label(small?(open?"Close navigation":"Open navigation"):(collapsed?"Expand navigation":"Collapse navigation")));
    close?.setAttribute("aria-label",label("Close navigation"));
    backdrop.setAttribute("aria-label",label("Close navigation"));
  }
  function shut(restore=true){
    if(!open)return;
    open=false;apply();
    if(restore)toggle.focus();
  }
  toggle.addEventListener("click",()=>{
    if(mobile.matches){
      if(open){shut();return;}
      open=true;apply();close?.focus();return;
    }
    collapsed=!collapsed;
    try{localStorage.setItem("nafas.personalNavCollapsed.v1",String(collapsed));}catch(_){}
    apply();
  });
  close?.addEventListener("click",()=>shut());
  backdrop.addEventListener("click",()=>shut());
  sidebar.querySelectorAll("a").forEach(a=>a.addEventListener("click",()=>shut(false)));
  document.addEventListener("keydown",e=>{
    if(!mobile.matches||!open)return;
    if(e.key==="Escape"){e.preventDefault();shut();return;}
    if(e.key!=="Tab")return;
    const items=[...sidebar.querySelectorAll("a,button")].filter(el=>el.getClientRects().length);
    if(!items.length)return;
    if(e.shiftKey&&document.activeElement===items[0]){e.preventDefault();items.at(-1).focus();}
    else if(!e.shiftKey&&document.activeElement===items.at(-1)){e.preventDefault();items[0].focus();}
  });
  mobile.addEventListener("change",()=>{open=false;apply();});
  window.addEventListener("nafas:languagechange",apply);
  document.querySelector(".header-notifications")?.addEventListener("click",()=>{
    const details=document.querySelector(".notification-details");if(details)details.open=true;
  });
  apply();
});