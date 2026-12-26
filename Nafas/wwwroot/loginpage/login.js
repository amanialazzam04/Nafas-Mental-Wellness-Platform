"use strict";

const passwordInput = document.getElementById("password");
const togglePassword = document.getElementById("toggle-password");
const togglePasswordLabel = document.getElementById("toggle-password-label");

try {
    if (!localStorage.getItem(NafasI18n.key)) NafasI18n.setLanguage("ar");
} catch (error) {
    NafasI18n.setLanguage("ar");
}

function updatePasswordToggleLabel() {
    const isHidden = passwordInput.type === "password";
    NafasI18n.setText(togglePasswordLabel, isHidden ? "common.show" : "common.hide");
    NafasI18n.setAttribute(togglePassword, "aria-label", isHidden ? "login.password.showLabel" : "login.password.hideLabel");
    togglePassword.setAttribute("aria-pressed", String(!isHidden));
}

togglePassword.addEventListener("click", function () {
    const isHidden = passwordInput.type === "password";
    passwordInput.type = isHidden ? "text" : "password";
    updatePasswordToggleLabel();
});

document.addEventListener("nafas:languagechange", updatePasswordToggleLabel);
updatePasswordToggleLabel();
