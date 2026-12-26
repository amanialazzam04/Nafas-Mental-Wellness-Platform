"use strict";
(function () {
    const button = document.querySelector("[data-motion-toggle]");
    if (!button) return;
    const media = window.matchMedia("(prefers-reduced-motion: reduce)");
    const key = "nafas.authMotionPaused.v1";
    let paused = false;
    try { paused = localStorage.getItem(key) === "true"; } catch (error) {}
    function render() {
        const arabic = window.NafasI18n?.getLanguage() === "ar";
        const reduced = media.matches;
        document.documentElement.dataset.authMotion = reduced || paused ? "paused" : "running";
        button.disabled = reduced;
        const label = reduced
            ? (arabic ? "الحركة مخفّضة" : "Reduced motion")
            : paused
                ? (arabic ? "استئناف الحركة" : "Resume motion")
                : (arabic ? "إيقاف الحركة" : "Pause motion");
        button.textContent = label;
        button.setAttribute("aria-label", reduced
            ? (arabic ? "الحركة مخفّضة وفق تفضيل النظام" : "Motion reduced by system preference")
            : paused
                ? (arabic ? "استئناف حركة الخلفية" : "Resume background animation")
                : (arabic ? "إيقاف حركة الخلفية مؤقتًا" : "Pause background animation"));
        button.hidden = false;
    }
    button.addEventListener("click", () => {
        if (media.matches) return;
        paused = !paused;
        try { localStorage.setItem(key, String(paused)); } catch (error) {}
        render();
    });
    media.addEventListener("change", render);
    document.addEventListener("nafas:languagechange", render);
    window.addEventListener("storage", event => {
        if (event.key === key) { paused = event.newValue === "true"; render(); }
    });
    window.addEventListener("pageshow", render);
    render();
}());
