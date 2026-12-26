"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const menu=document.getElementById("menu-button"), sidebar=document.getElementById("sidebar"), overlay=document.getElementById("sidebar-overlay");
  function toggle(open) {
    sidebar?.classList.toggle("open",open); overlay?.classList.toggle("visible",open);
    menu?.setAttribute("aria-expanded",String(open));
  }
  menu?.addEventListener("click",()=>toggle(!sidebar?.classList.contains("open")));
  overlay?.addEventListener("click",()=>toggle(false));
  document.addEventListener("keydown",e=>{if(e.key==="Escape")toggle(false)});
});
