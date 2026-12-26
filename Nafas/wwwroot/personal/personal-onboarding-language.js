"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const language=document.getElementById("onboarding-form")?.dataset.language;
  if(["ar","en"].includes(language)) window.NafasPersonalI18n?.setLanguage(language);
});
