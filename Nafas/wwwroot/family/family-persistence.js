"use strict";
window.NafasFamilyPersistence = (() => {
  const token = () => document.querySelector("#family-persistence-token input")?.value;
  let queue = Promise.resolve();
  function message() {
    let box = document.getElementById("family-persistence-status");
    if (!box) {
      box = document.createElement("p"); box.id = "family-persistence-status";
      box.setAttribute("role", "status");
      (document.querySelector("main") || document.body).prepend(box);
    }
    box.textContent = document.documentElement.lang === "ar"
      ? "تعذر حفظ البيانات أو تحميلها. يرجى إعادة المحاولة."
      : "Could not save or load your progress. Please try again.";
  }
  async function load() {
    const r = await fetch("/Family/FamilyLearningData", { credentials: "same-origin", cache: "no-store" });
    if (!r.ok || r.redirected) throw Error("load");
    return r.json();
  }
  function post(action, fields) {
    const run = async () => {
      const csrf = token(); if (!csrf) throw Error("token");
      for (let n = 0; n < 3; n++) {
        const body = new URLSearchParams({ ...fields, __RequestVerificationToken: csrf });
        const r = await fetch("/Family/" + action, { method: "POST", credentials: "same-origin", body });
        if (r.status === 409 && n < 2) { await new Promise(resolve => setTimeout(resolve, 75 * (n + 1))); continue; }
        if (!r.ok || r.redirected) throw Error("save");
        return r.headers.get("content-type")?.includes("application/json") ? r.json() : null;
      }
      throw Error("save");
    };
    const result = queue.then(run); queue = result.catch(() => {}); return result;
  }
  return { load, post, message };
})();

