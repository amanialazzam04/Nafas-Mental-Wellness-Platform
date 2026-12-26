"use strict";

document.addEventListener("DOMContentLoaded", function () {
  const form = document.getElementById("therapist-application-form");
  if (!form) return;

  const feedback = form.querySelector("[data-upload-feedback]");
  const submitButton = form.querySelector("[data-submit-application]");

  form.querySelectorAll("[data-file-input]").forEach(function (input) {
    input.addEventListener("change", function () {
      const output = input.parentElement?.querySelector("[data-file-name]");
      if (!output) return;

      const files = Array.from(input.files || []);
      output.textContent = files.length ? files.map(file => file.name).join(", ") : "No file selected.";
    });
  });

  if (form.dataset.wizardManaged === "true") return;

  form.addEventListener("submit", function (event) {
    if (!form.checkValidity()) {
      form.reportValidity();
      event.preventDefault();
      return;
    }

    if (submitButton) submitButton.disabled = true;
    if (feedback) feedback.textContent = "Submitting application securely…";
  });
});
