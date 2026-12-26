"use strict";
document.addEventListener("DOMContentLoaded", () => {
  const editor = document.getElementById("profile-editor");
  document.querySelector("[data-open-editor]")?.addEventListener("click", () => {
    if (editor) { editor.open = true; requestAnimationFrame(() => editor.querySelector("input[name=displayName]")?.focus({preventScroll:true})); }
  });
  document.querySelector("[data-cancel-editor]")?.addEventListener("click", () => {
    document.getElementById("personal-profile-form")?.reset();
    if (editor) { editor.open = false; editor.querySelector("summary")?.focus(); }
  });
  const profile = document.getElementById("personal-profile-form");
  const feedback = document.getElementById("profile-name-feedback");
  if (profile && feedback) {
    new MutationObserver(() => {
      if (feedback.textContent !== window.NafasPersonalI18n?.t("Profile updated.")) return;
      for (const key of ["displayName","phone","birthDate","pronouns"]) {
        const value = profile.elements[key].value;
        const field = document.querySelector('[data-field="'+key+'"]');
        if (field) field.textContent = value || "—";
      }
      const name = document.querySelector("[data-display-name]");
      if (name) name.textContent = profile.elements.displayName.value;
      for (const field of profile.querySelectorAll("input,select")) {
        if (field.tagName === "SELECT") for (const option of field.options) option.defaultSelected = option.selected;
        else field.defaultValue = field.value;
      }
    }).observe(feedback, {childList:true, characterData:true, subtree:true});
  }
  const profileLink = document.querySelector("[data-profile-link]");
  if (profileLink) profileLink.addEventListener("click", () => { try { sessionStorage.setItem("nafas.profile.openEditor","1"); } catch (_) {} });
  if (editor && location.hash === "#profile-editor") {
    try { if (sessionStorage.getItem("nafas.profile.openEditor")) { editor.open = true; sessionStorage.removeItem("nafas.profile.openEditor"); } } catch (_) {}
  }
  document.querySelector("[data-open-guide]")?.addEventListener("click", () => document.querySelector(".ng-launcher")?.click());
  const notifications = document.querySelector("[data-notification-form]");
  notifications?.addEventListener("submit", async event => {
    event.preventDefault();
    const button = notifications.querySelector("button");
    const feedback = notifications.querySelector("[data-notification-feedback]");
    button.disabled = true;
    try {
      const response = await fetch(notifications.action, {method:"POST",body:new FormData(notifications),credentials:"same-origin"});
      if (!response.ok || !response.redirected || new URL(response.url).pathname !== "/Personal/Profile") throw Error();
      feedback.textContent = window.NafasPersonalI18n?.t("Notification preferences updated.") || "Notification preferences updated.";
    } catch (_) {
      feedback.textContent = window.NafasPersonalI18n?.t("Could not save or load your data. Please try again.") || "Could not save or load your data. Please try again.";
    } finally { button.disabled = false; }
  });
  const search = document.querySelector("[data-faq-search]");
  if (search) {
    const openTopic = () => {
      const target = document.getElementById(location.hash.slice(1));
      if (target?.matches(".pf-faq")) target.open = true;
    };
    window.addEventListener("hashchange", openTopic);
    openTopic();
    const normalize = s => s.toLocaleLowerCase().normalize("NFKC").replace(/[\u064B-\u065F\u0670ـ]/g,"").replace(/[أإآ]/g,"ا").trim();
    const filter = () => {
      const query = normalize(search.value);
      let count = 0;
      document.querySelectorAll(".pf-faq").forEach(item => {
        const match = !query || normalize(item.textContent).includes(query);
        item.hidden = !match; if (match) count++;
      });
      document.querySelector("[data-faq-empty]").hidden = count !== 0;
    };
    search.addEventListener("input", filter);
    window.addEventListener("nafas:languagechange", () => requestAnimationFrame(filter));
  }
  const fields = document.getElementById("personal-preferences-fields");
  if (fields) {
    for (const [name,title] of [["goal","Goals"],["interest","Interests"],["activity","Activities"]]) {
      const group = document.createElement("fieldset"), legend = document.createElement("legend");
      legend.textContent = title; group.append(legend);
      fields.querySelectorAll('input[name="'+name+'"]').forEach(input => group.append(input.closest("label")));
      fields.append(group);
    }
    const select = fields.querySelector("select");
    if (select) {
      const label = document.createElement("label");
      label.append(document.createTextNode("Support style"), select); fields.append(label);
    }
  }
});
