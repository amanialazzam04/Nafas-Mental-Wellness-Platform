"use strict";
document.addEventListener("DOMContentLoaded", async function () {
  const root = document.getElementById("admin-published-content");
  if (!root) return;
  if (root.closest(".personal-wellness")) {
    let request = 0;
    async function load() {
      const current = ++request;
      const language = document.documentElement.lang === "ar" ? "ar" : "en";
      try {
        const response = await fetch("/Shared/Published?audience=Personal&language=" + language);
        if (!response.ok || response.redirected) throw Error();
        const rows = await response.json();
        if (current !== request) return;
        root.replaceChildren();
        if (!rows.length) {
          const empty = document.createElement("p");
          empty.textContent = language === "ar" ? "لا توجد موارد عافية منشورة حاليًا." : "No wellness resources are published yet.";
          root.append(empty);
        }
        for (const row of rows) {
          const card = document.createElement("article"), title = document.createElement("h3"), body = document.createElement("p");
          card.className = "education-card"; title.textContent = row.title; body.textContent = row.body;
          card.append(title, body); root.append(card);
        }
      } catch {
        if (current !== request) return;
        const message = document.createElement("p");
        message.textContent = language === "ar" ? "الموارد المنشورة غير متاحة حاليًا." : "Published resources are currently unavailable.";
        root.replaceChildren(message);
      }
    }
    window.addEventListener("nafas:languagechange", () => void load());
    void load();
    return;
  }
  const message = document.createElement("p");
  message.textContent = document.documentElement.lang === "ar"
    ? "الموارد المنشورة غير متاحة حاليًا."
    : "Published resources are currently unavailable.";
  root.replaceChildren(message);
  const audience=location.pathname.toLowerCase().includes("/family")?"Family":"Personal";
  try {
    const response=await fetch("/Shared/Published?audience="+audience+"&language="+(document.documentElement.lang==="ar"?"ar":"en"));
    if(!response.ok)return;
    const rows=await response.json(); if(!rows.length)return;
    root.replaceChildren();
    for(const row of rows){
      const card=document.createElement("article"), title=document.createElement("h3"), body=document.createElement("p");
      card.className="education-card";title.textContent=row.title;body.textContent=row.body;
      card.append(title,body);root.append(card);
    }
  } catch { /* Keep the unavailable message. */ }
});
