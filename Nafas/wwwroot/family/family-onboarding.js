"use strict";

document.addEventListener("DOMContentLoaded", function () {
  const form = document.getElementById("family-onboarding-server-form");
  const panel = document.getElementById("onboarding-panel");
  const fill = document.getElementById("onboarding-progress-fill");
  const errorBox = document.getElementById("family-onboarding-error");
  if (!form || !panel || !fill) return;

  const accountName = form.dataset.accountName || "";
  const t = (english, values) => window.NafasFamilyI18n ? window.NafasFamilyI18n.t(english, values) : english;
  const options = [
    [],
    ["A family member", "A friend", "A partner", "Someone else", "I am here to learn"],
    ["Understanding depression", "Understanding anxiety", "Improving communication", "Providing emotional support", "Understanding crisis situations", "Taking care of myself while supporting others"]
  ];
  let serverGoals = [];
  try { serverGoals = JSON.parse(form.dataset.serverGoals || "[]"); } catch (_) { serverGoals = []; }
  const data = {
    goals: Array.isArray(serverGoals) ? serverGoals : [],
    supportingRole: form.dataset.serverSupportingRole || "",
    skippedConnection: false
  };
  const token = form.querySelector('input[name="__RequestVerificationToken"]')?.value;
  let saveQueue = Promise.resolve();
  let step = 0;

  if (form.dataset.serverError && errorBox) errorBox.textContent = form.dataset.serverError;

  function el(tag, text, cls) {
    const node = document.createElement(tag);
    if (text) node.textContent = text;
    if (cls) node.className = cls;
    return node;
  }

  function saveProgress() {
    if (!token) return;
    const snapshot = { supportingRole: data.supportingRole, goals: [...data.goals] };
    const body = new URLSearchParams();
    body.set("__RequestVerificationToken", token);
    body.set("supportingRole", snapshot.supportingRole);
    snapshot.goals.forEach(goal => body.append("goal", goal));
    saveQueue = saveQueue.catch(() => {}).then(async () => {
      const response = await fetch("/Family/SaveOnboardingProgress", {
        method: "POST",
        credentials: "same-origin",
        headers: { "Content-Type": "application/x-www-form-urlencoded" },
        body
      });
      if (response.status !== 204) throw new Error("Onboarding progress was not saved.");
    }).catch(() => {
      if (errorBox) errorBox.textContent = t("Could not save your onboarding progress. Please try again.");
    });
  }

  function submitCompletion(skipped, skippedConnection) {
    data.skippedConnection = Boolean(skippedConnection);
    document.getElementById("server-supporting-role").value = data.supportingRole;
    document.getElementById("server-skipped").value = skipped ? "true" : "false";
    document.getElementById("server-skipped-connection").value = data.skippedConnection ? "true" : "false";
    const goals = document.getElementById("server-goals");
    goals.replaceChildren();
    data.goals.forEach(value => {
      const input = document.createElement("input");
      input.type = "hidden";
      input.name = "goal";
      input.value = value;
      goals.append(input);
    });
    saveQueue.catch(() => {}).then(() => HTMLFormElement.prototype.submit.call(form));
  }

  function render() {
    fill.style.width = `${(step + 1) * 25}%`;
    panel.replaceChildren();
    const eyebrow = el("p", t("Step {step} of 4", { step: step + 1 }), "onboarding-eyebrow");
    const title = el("h1"); title.id = "onboarding-title";
    const description = el("p");
    panel.append(eyebrow, title, description);
    if (step === 0) {
      title.textContent = t("A welcoming space for supporters");
      description.textContent = t("Learn about mental health, practise supportive conversations and explore guidance. You can use every general resource without connecting to another account.");
      panel.append(el("p", t(accountName ? "Welcome, {name}." : "Welcome, friend.", { name: accountName })));
    } else if (step === 1 || step === 2) {
      const isGoals = step === 2;
      title.textContent = t(isGoals ? "What would you like to learn?" : "Who brings you here?");
      description.textContent = t(isGoals ? "Choose any topics that matter to you." : "There is no single kind of supporter. Choose the closest fit, or come simply to learn.");
      const group = el("div", "", "onboarding-options"); group.setAttribute("role", "group");
      options[step].forEach(label => {
        const row = el("label", "", "onboarding-option"), input = el("input");
        input.type = isGoals ? "checkbox" : "radio";
        input.name = isGoals ? "goal" : "supporting";
        input.value = label;
        input.checked = isGoals ? data.goals.includes(label) : data.supportingRole === label;
        input.addEventListener("change", () => {
          if (isGoals) data.goals = [...group.querySelectorAll("input:checked")].map(item => item.value);
          else data.supportingRole = label;
          saveProgress();
        });
        row.append(input, el("span", t(label))); group.append(row);
      });
      panel.append(group);
    } else {
      title.textContent = t("Connect with a loved one?");
      description.textContent = t("Connecting is optional. A Family Subscription is required to establish new connections and access authorized shared wellness summaries. Your learning and guidance remain free.");
      const note = el("div", "", "onboarding-plan-note");
      note.append(el("strong", t("Plan details are not configured in this demo.")), el("p", t("You can review the connection workflow later from My Loved Ones. No price is assumed or charged.")));
      panel.append(note);
    }

    const actions = el("div", "", "onboarding-actions");
    const back = el("button", t("Back")); back.type = "button"; back.disabled = step === 0;
    back.addEventListener("click", () => { step = Math.max(0, step - 1); render(); });
    const group = el("div", "", "action-group");
    const skip = el("button", t(step === 3 ? "Skip connection" : "Skip")); skip.type = "button";
    skip.addEventListener("click", () => submitCompletion(step !== 3, step === 3));
    const next = el("button", t(step === 3 ? "Finish" : "Next"), "primary-button"); next.type = "button";
    next.addEventListener("click", () => {
      if (step === 1 && !data.supportingRole) { description.textContent = t("Choose an option, or use Skip to continue."); return; }
      if (step < 3) { step++; render(); }
      else submitCompletion(false, false);
    });
    group.append(skip, next); actions.append(back, group); panel.append(actions);
  }

  render();
});
