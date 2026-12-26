"use strict";
// Placement is CSS-only. Keep the launcher inside the fixed guide surface.
(() => {
  const root = document.querySelector(".personal-shell:is(.personal-dashboard,.personal-ai-support,.personal-wellness,.personal-journal) [data-nafas-guide]");
  const launcher = root?.querySelector(".ng-launcher");
  const dock = document.querySelector(".personal-guide-dock");
  if (!root || !launcher) return;
  if (launcher.parentElement !== root) root.prepend(launcher);
  delete launcher.dataset.dock;
  launcher.style.removeProperty("--personal-launcher-y");
  if (dock) dock.hidden = true;

  // On narrow Journal screens the open guide uses a separate viewport region.
  // Preserve the page's scroll position when moving between the two scroll areas.
  if (!document.body.classList.contains("personal-journal")) return;
  const panel = root.querySelector(".ng-panel");
  const layout = document.querySelector(".app-layout");
  const narrow = matchMedia("(max-width:1199px)");
  if (!panel || !layout) return;
  let pageScroll = 0, openScroll = 0, wasOpen = false;
  layout.addEventListener("scroll", () => {
    if (wasOpen && narrow.matches) openScroll = layout.scrollTop;
  }, {passive:true});
  launcher.addEventListener("click", () => {
    if (narrow.matches) pageScroll = window.scrollY;
  }, true);
  new MutationObserver(() => {
    const open = !panel.hidden;
    if (open === wasOpen) return;
    wasOpen = open;
    if (!narrow.matches) return;
    if (open) {
      openScroll = pageScroll;
      requestAnimationFrame(() => {
        layout.scrollTop = pageScroll;
        openScroll = layout.scrollTop;
      });
    } else {
      const position = openScroll;
      requestAnimationFrame(() => { window.scrollTo(0, position); });
    }
  }).observe(panel, {attributes:true,attributeFilter:["hidden"]});
})();
