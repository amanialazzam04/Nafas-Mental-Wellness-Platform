"use strict";
(() => {
  const host = document.querySelector("[data-booking-filters]");
  if (!host) return;
  const buttons = [...host.querySelectorAll("[data-booking-filter]")];
  const sections = [...document.querySelectorAll("[data-booking-category]")];
  function select(value) {
    buttons.forEach(button => button.setAttribute("aria-pressed", String(button.dataset.bookingFilter === value)));
    sections.forEach(section => { section.hidden = value !== "all" && section.dataset.bookingCategory !== value; });
  }
  buttons.forEach(button => button.addEventListener("click", () => select(button.dataset.bookingFilter)));
  host.hidden = false;
  select("all");
})();
