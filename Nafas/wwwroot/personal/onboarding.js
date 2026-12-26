"use strict";
document.addEventListener("DOMContentLoaded", function () {
  const form = document.getElementById("onboarding-form");
  const accountEmail = form?.dataset.accountEmail?.trim().toLowerCase();
  if (!form || !accountEmail) { location.replace("/Account/Login"); return; }
  const storagePrefix = "nafas.personal.v1:" + accountEmail + ":";
  const steps = [...document.querySelectorAll(".onboarding-step")];
  const back = document.getElementById("back-button"), skip = document.getElementById("skip-button");
  const next = document.getElementById("next-button"), finish = document.getElementById("finish-button");
  const progress = document.getElementById("onboarding-progress"), fill = document.getElementById("progress-fill");
  const count = document.getElementById("step-count"), label = document.getElementById("progress-label");
  const feedback = document.getElementById("onboarding-feedback");
  const labels = ["Welcome", "Personal Goals", "Preferences", "Support Network"];
  let current = 0;
  if (form.dataset.serverError) feedback.textContent = form.dataset.serverError;
  function render() {
    steps.forEach((step, index) => { step.hidden = index !== current; });
    back.hidden = current === 0;
    next.hidden = current === steps.length - 1;
    finish.hidden = current !== steps.length - 1;
    skip.hidden = current === steps.length - 1;
    count.textContent = "Step " + (current + 1) + " of " + steps.length;
    label.textContent = labels[current];
    progress.setAttribute("aria-valuenow", String(current + 1));
    fill.style.width = ((current + 1) / steps.length * 100) + "%";
    const heading = steps[current].querySelector("h1");
    heading?.setAttribute("tabindex", "-1");
    heading?.focus();
  }
  async function saveDraft() {
    try { const r=await fetch("/Personal/SaveOnboardingDraft",{method:"POST",body:new FormData(form)}); if(!r.ok||r.redirected)throw Error();return true; }
    catch {feedback.textContent="Could not save your progress. Please try again.";return false;}
  }
  function selected(name) { return [...document.querySelectorAll('input[name="' + name + '"]:checked')].map(input => input.value); }
  function complete(status) {
    const preferences = {
      goals: selected("goal"),
      language: document.getElementById("preferred-language").value || "",
      interests: selected("interest"),
      activities: selected("activity"),
      supportStyle: document.getElementById("support-style").value || ""
    };
    document.getElementById("onboarding-skipped").value = status === "skipped" ? "true" : "false";
    form.submit();
  }
  back.addEventListener("click", function () { if (current > 0) { current -= 1; feedback.textContent = ""; render(); } });
  next.addEventListener("click", async function () { if (current < steps.length - 1) { next.disabled=true; const saved=await saveDraft(); next.disabled=false; if(saved){current += 1; feedback.textContent = ""; render();} } });
  skip.addEventListener("click", function () { complete("skipped"); });
  form.addEventListener("submit", function (event) { event.preventDefault(); complete("complete"); });
  render();
});
