"use strict";
document.addEventListener("DOMContentLoaded", () => {
  function render() {
    const ar = document.documentElement.lang === "ar";
    document.querySelectorAll("[data-public-en][data-public-ar]").forEach(el => {
      el.textContent = ar ? el.dataset.publicAr : el.dataset.publicEn;
    });
    document.querySelectorAll("[data-public-placeholder-en]").forEach(el => {
      el.placeholder = ar ? el.dataset.publicPlaceholderAr : el.dataset.publicPlaceholderEn;
    });
  }
  render();
  document.addEventListener("nafas:languagechange", render);
  document.querySelectorAll("[data-open-public-guide]").forEach(button => button.addEventListener("click", () => {
    document.querySelector(".ng-launcher")?.click();
  }));
});
