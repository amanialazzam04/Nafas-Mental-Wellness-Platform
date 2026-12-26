"use strict";

const registerForm = document.getElementById("register-form");
const passwordInput = document.getElementById("password");
const confirmPasswordInput = document.getElementById("confirm-password");
const togglePasswordButton = document.getElementById("toggle-password");

function updatePasswordToggleLabel() {
    const showPassword = passwordInput.type === "password";
    NafasI18n.setText(togglePasswordButton, showPassword ? "common.show" : "common.hide");
    NafasI18n.setAttribute(togglePasswordButton, "aria-label", showPassword ? "login.password.showLabel" : "login.password.hideLabel");
    togglePasswordButton.setAttribute("aria-pressed", String(!showPassword));
}

togglePasswordButton.addEventListener("click", function () {
    const showPassword = passwordInput.type === "password";
    passwordInput.type = showPassword ? "text" : "password";
    updatePasswordToggleLabel();
});

document.addEventListener("nafas:languagechange", updatePasswordToggleLabel);
updatePasswordToggleLabel();

registerForm.querySelectorAll("input").forEach(function (input) {
    input.addEventListener("input", function () {
        input.removeAttribute("aria-invalid");
    });
});

function translateRegistration() {
    document.querySelectorAll("[data-register-text]").forEach(function (element) {
        NafasI18n.setText(element, element.dataset.registerText);
    });
    document.querySelectorAll("[data-register-placeholder]").forEach(function (element) {
        NafasI18n.setAttribute(element, "placeholder", element.dataset.registerPlaceholder);
    });
}
document.addEventListener("nafas:languagechange", translateRegistration);
translateRegistration();
