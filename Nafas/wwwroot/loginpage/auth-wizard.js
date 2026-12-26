"use strict";
(function () {
    const form = document.querySelector("[data-wizard]");
    if (!form || !window.NafasAuth) return;
    const auth = window.NafasAuth;
    const sections = Array.from(form.querySelectorAll("[data-step]"));
    const progress = Array.from(document.querySelectorAll("[data-progress]"));
    const fields = {
        1: [],
        2: [["full-name","client-name"],["email","client-email"]],
        3: [["password","client-password"],["confirm-password","client-confirm"],["terms","client-terms"]]
    };
    sections.forEach(section => section.addEventListener("animationend", event => {
        if (event.animationName === "auth-step-enter") section.classList.remove("step-enter");
    }));
    let step = Math.min(3, Math.max(1, Number(form.dataset.startStep) || 1));
    form.noValidate = true;
    function show(next, focus) {
        step = next;
        sections.forEach(section => {
            const active = Number(section.dataset.step) === step;
            section.classList.remove("step-enter");
            section.hidden = !active;
            if (active && focus) section.classList.add("step-enter");
        });
        progress.forEach(item => {
            if (Number(item.dataset.progress) === step) item.setAttribute("aria-current","step");
            else item.removeAttribute("aria-current");
        });
        form.querySelectorAll("[data-next], [data-back]").forEach(button => button.hidden = false);
        if (focus) document.getElementById("step-title-" + step).focus();
    }
    function valid(number) {
        let first = null;
        for (const [id, target] of fields[number]) {
            const input = document.getElementById(id);
            if (!auth.check(input, document.getElementById(target), true) && !first) first = input;
        }
        return first;
    }
    function next() {
        const first = valid(step);
        if (first) { first.focus(); return; }
        if (step < 3) show(step + 1, true);
    }
    form.querySelectorAll("[data-next]").forEach(button => button.addEventListener("click", next));
    form.querySelectorAll("[data-back]").forEach(button => button.addEventListener("click", () => {
        if (step > 1) show(step - 1, true);
    }));
    form.addEventListener("input", event => {
        const input = event.target;
        for (const group of Object.values(fields)) {
            for (const [id, target] of group) {
                if (input.id === id) {
                    auth.error(input, document.getElementById(target), "");
                    const section = input.closest(".auth-field");
                    section?.querySelectorAll(".auth-error:not([data-client-error])").forEach(el => el.hidden = true);
                }
            }
        }
    });
    form.addEventListener("submit", event => {
        if (step < 3) { event.preventDefault(); next(); return; }
        for (let number = 1; number <= 3; number++) {
            const first = valid(number);
            if (first) {
                event.preventDefault();
                show(number, false);
                first.focus();
                return;
            }
        }
        if (!auth.lock(form)) event.preventDefault();
    });
    show(step, false);
}());

