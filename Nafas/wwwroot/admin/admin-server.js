"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const sidebar=document.getElementById("admin-sidebar"), overlay=document.getElementById("admin-sidebar-overlay"),
    menu=document.getElementById("admin-menu-button"), host=document.querySelector(".topbar-actions");
  function toggle(open) {
    sidebar?.classList.toggle("open",open); overlay?.classList.toggle("visible",open);
    menu?.setAttribute("aria-expanded",String(open));
  }
  menu?.addEventListener("click",()=>toggle(!sidebar?.classList.contains("open")));
  overlay?.addEventListener("click",()=>toggle(false));
  document.addEventListener("keydown",e=>{if(e.key==="Escape")toggle(false);});
  if(!host)return;
  const group=document.createElement("div"), button=document.createElement("button"), panel=document.createElement("section");
  group.className="admin-notifications";button.type="button";button.className="secondary-button";
  button.textContent="Notifications";button.setAttribute("aria-expanded","false");
  panel.className="admin-notification-panel";panel.hidden=true;group.append(button,panel);host.prepend(group);
  async function load() {
    const r=await fetch("/Admin/AdminNotifications",{cache:"no-store"});
    if(!r.ok||r.redirected)throw Error();
    const data=await r.json();panel.replaceChildren();button.textContent="Notifications ("+data.unreadCount+")";
    for(const item of data.items) {
      const row=document.createElement("p");
      row.textContent=item.displayText;
      if(!item.isRead) {
        const read=document.createElement("button");read.type="button";read.textContent="Mark read";
        read.onclick=async()=>{
          const token=document.querySelector('#admin-antiforgery input[name="__RequestVerificationToken"]')?.value;
          if(!token)return;
          const response=await fetch("/Admin/ReadAdminNotification",{method:"POST",body:new URLSearchParams({notificationId:item.notificationId,__RequestVerificationToken:token})});
          if(response.ok&&!response.redirected)await load();
        };row.append(read);
      }
      panel.append(row);
    }
    if(!data.items.length)panel.textContent="No notifications.";
  }
  button.onclick=async()=>{panel.hidden=!panel.hidden;button.setAttribute("aria-expanded",String(!panel.hidden));if(!panel.hidden)try{await load();}catch{panel.textContent="Unavailable";}};
});
