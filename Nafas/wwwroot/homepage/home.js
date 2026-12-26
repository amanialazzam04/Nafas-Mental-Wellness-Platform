document.addEventListener("DOMContentLoaded", () => {
  const root = document.documentElement;
  const reduced = window.matchMedia("(prefers-reduced-motion: reduce)");
  const header = document.querySelector(".site-header");
  const menu = document.querySelector(".menu-toggle");
  const nav = document.querySelector(".nav-content");
  const video = document.getElementById("hero-video");
  let activeVideo = video;
  const control = document.getElementById("hero-motion-control");
  const hero = document.querySelector(".hero");
  const arabic = () => root.lang === "ar";

  function translate() {
    const language = arabic() ? "ar" : "en";
    document.querySelectorAll("[data-en][data-ar]").forEach(el => { el.textContent = el.dataset[language]; });
    document.querySelectorAll("[data-aria-en][data-aria-ar]").forEach(el => {
      el.setAttribute("aria-label", el.dataset[language === "ar" ? "ariaAr" : "ariaEn"]);
    });
    document.querySelectorAll("[data-alt-en][data-alt-ar]").forEach(el => {
      el.alt = el.dataset[language === "ar" ? "altAr" : "altEn"];
    });
    if (control && video) updateVideoControl();
  }
  function closeMenu() {
    nav?.classList.remove("open");
    menu?.setAttribute("aria-expanded", "false");
    if (menu) menu.setAttribute("aria-label", arabic() ? "افتح القائمة" : "Open navigation");
  }
  menu?.addEventListener("click", () => {
    const open = nav.classList.toggle("open");
    menu.setAttribute("aria-expanded", String(open));
    menu.setAttribute("aria-label", open ? (arabic() ? "أغلق القائمة" : "Close navigation") : (arabic() ? "افتح القائمة" : "Open navigation"));
  });
  nav?.querySelectorAll("a, [data-open-public-guide]").forEach(a => a.addEventListener("click", closeMenu));
  document.addEventListener("keydown", e => {
    if (e.key === "Escape" && nav?.classList.contains("open")) { closeMenu(); menu.focus(); }
  });
  document.addEventListener("click", e => { if (header && !header.contains(e.target)) closeMenu(); });
  window.addEventListener("resize", () => { if (window.innerWidth > 900) closeMenu(); }, { passive: true });
  const updateHeader = () => header?.classList.toggle("scrolled", window.scrollY > 16);
  window.addEventListener("scroll", updateHeader, { passive: true });
  updateHeader();

  function updateVideoControl() {
    if (!video || !control) return;
    control.textContent = activeVideo.paused
      ? (arabic() ? "تشغيل حركة الخلفية" : "Play background motion")
      : (arabic() ? "إيقاف حركة الخلفية مؤقتًا" : "Pause background motion");
  }
  if (video && control) {
    const preferenceKey = "nafas.heroMotionPaused.v1";
    let userPaused = false;
    try { userPaused = localStorage.getItem(preferenceKey) === "true"; } catch (error) {}
    const alternate = video.cloneNode(true);
    alternate.removeAttribute("id");
    alternate.removeAttribute("autoplay");
    alternate.classList.add("hero-loop-layer");
    alternate.muted = true;
    alternate.playsInline = true;
    alternate.style.cssText = "opacity:0;z-index:0";
    video.after(alternate);
    video.style.zIndex = "1";
    let wanted = false, frame = 0, incoming = null, starting = false, loopAvailable = true;
    let lastTime = 0;
    const other = () => activeVideo === video ? alternate : video;
    const resetFade = () => {
      incoming = null;
      starting = false;
      const idle = other();
      idle.pause();
      idle.style.opacity = "0";
      idle.style.zIndex = "0";
      activeVideo.style.opacity = "1";
      activeVideo.style.zIndex = "1";
    };
    const tick = () => {
      frame = 0;
      if (!wanted || activeVideo.paused) return;
      const current = activeVideo;
      const remaining = current.duration - current.currentTime;
      const wrapped = current.currentTime < lastTime - 0.5;
      const fadeSeconds = Math.min(0.7, current.duration / 4);
      if (!incoming && !starting && (!Number.isFinite(remaining) || remaining > fadeSeconds + 0.1)) return;
      if (loopAvailable && Number.isFinite(remaining) && !incoming && !starting &&
          remaining <= fadeSeconds && remaining > 0.18) {
        const next = other();
        starting = true;
        try { next.currentTime = 0; } catch (error) {}
        next.muted = true;
        next.play().then(() => {
          starting = false;
          if (!wanted || activeVideo !== current) { next.pause(); return; }
          incoming = next;
          next.style.zIndex = "2";
          next.style.opacity = "0";
        }).catch(() => { starting = false; loopAvailable = false; });
      }
      if (incoming) {
        const progress = wrapped ? 1 : Math.max(0, Math.min(1, 1 - remaining / fadeSeconds));
        incoming.style.opacity = String(progress);
        if (progress >= 0.98) {
          const previous = activeVideo;
          activeVideo = incoming;
          incoming = null;
          activeVideo.style.zIndex = "1";
          activeVideo.style.opacity = "1";
          previous.pause();
          previous.style.opacity = "0";
          previous.style.zIndex = "0";
          updateVideoControl();
        }
      }
      lastTime = activeVideo.currentTime;
      frame = requestAnimationFrame(tick);
    };
    const schedule = () => { if (!frame && wanted) frame = requestAnimationFrame(tick); };
    document.addEventListener("visibilitychange", () => {
      if (document.hidden && frame) { cancelAnimationFrame(frame); frame = 0; }
      else if (!document.hidden) schedule();
    });
    const savePreference = () => {
      try { localStorage.setItem(preferenceKey, String(userPaused)); } catch (error) {}
    };
    const play = () => {
      delete root.dataset.heroStartPaused;
      wanted = true;
      activeVideo.play().then(schedule).catch(() => { wanted = false; updateVideoControl(); });
    };
    const pause = () => {
      wanted = false;
      if (frame) cancelAnimationFrame(frame);
      frame = 0;
      activeVideo.pause();
      resetFade();
      updateVideoControl();
    };
    video.muted = true;
    video.playsInline = true;
    video.loop = true;
    // Both layers use the original file. The incoming layer fades over the
    // outgoing frame before the players exchange roles.
    [video, alternate].forEach(layer => {
      layer.addEventListener("playing", () => {
        if (layer === activeVideo) {
          hero.classList.add("video-playing");
          updateVideoControl();
          schedule();
        }
      });
      layer.addEventListener("pause", () => { if (layer === activeVideo) updateVideoControl(); });
      layer.addEventListener("timeupdate", () => { if (layer === activeVideo && layer.duration - layer.currentTime < 1) schedule(); });
    });
    const onError = () => {
      hero.classList.remove("video-playing");
      video.style.visibility = "hidden";
      control.hidden = true;
    };
    video.addEventListener("error", onError);
    video.querySelector("source")?.addEventListener("error", onError);
    alternate.addEventListener("error", () => {
      loopAvailable = false;
      if (activeVideo === alternate) {
        activeVideo = video;
        resetFade();
        if (wanted) play();
      } else resetFade();
    });
    if (reduced.matches || userPaused) {
      video.autoplay = false;
      pause();
    } else {
      video.autoplay = true;
      play();
    }
    control.hidden = false;
    control.addEventListener("click", () => {
      userPaused = !activeVideo.paused;
      savePreference();
      if (userPaused) pause();
      else play();
    });
    reduced.addEventListener("change", () => {
      if (reduced.matches) {
        video.autoplay = false;
        pause();
        hero.classList.remove("video-playing");
      } else if (!userPaused) {
        video.autoplay = true;
        play();
      }
      updateVideoControl();
    });
    updateVideoControl();
  }

  const tabs = [...document.querySelectorAll("[data-tab]")];
  function selectTab(index, focus) {
    tabs.forEach((tab, i) => {
      tab.setAttribute("aria-selected", String(i === index));
      tab.tabIndex = i === index ? 0 : -1;
      document.getElementById(tab.getAttribute("aria-controls")).hidden = i !== index;
    });
    if (focus) tabs[index].focus();
  }
  tabs.forEach((tab, i) => {
    tab.addEventListener("click", () => selectTab(i, false));
    tab.addEventListener("keydown", e => {
      let next;
      if (e.key === "Home") next = 0;
      else if (e.key === "End") next = tabs.length - 1;
      else if (e.key === "ArrowRight" || e.key === "ArrowLeft") {
        const forward = arabic() ? e.key === "ArrowLeft" : e.key === "ArrowRight";
        next = (i + (forward ? 1 : -1) + tabs.length) % tabs.length;
      } else return;
      e.preventDefault(); selectTab(next, true);
    });
  });

  const track = document.querySelector("[data-profile-track]");
  const prev = document.querySelector("[data-prev]");
  const next = document.querySelector("[data-next]");
  if (track && prev && next) {
    const update = () => {
      const offset = Math.abs(track.scrollLeft);
      prev.disabled = offset < 2;
      next.disabled = offset + track.clientWidth >= track.scrollWidth - 2;
    };
    const move = direction => {
      const width = track.querySelector(".profile-card").getBoundingClientRect().width + 16;
      track.scrollBy({ left: width * direction * (arabic() ? -1 : 1), behavior: reduced.matches ? "instant" : "smooth" });
    };
    prev.addEventListener("click", () => move(-1));
    next.addEventListener("click", () => move(1));
    track.addEventListener("scroll", update, { passive: true });
    track.addEventListener("keydown", e => {
      if (e.target !== track || !["ArrowLeft","ArrowRight"].includes(e.key)) return;
      e.preventDefault(); move((arabic() ? e.key === "ArrowLeft" : e.key === "ArrowRight") ? 1 : -1);
    });
    window.addEventListener("resize", update, { passive: true });
    document.addEventListener("nafas:languagechange", () => { track.scrollLeft = 0; update(); });
    update();
  }

  const year = document.getElementById("year");
  if (year) year.textContent = new Date().getFullYear();
  document.addEventListener("nafas:languagechange", () => { translate(); closeMenu(); });
  translate();
});
