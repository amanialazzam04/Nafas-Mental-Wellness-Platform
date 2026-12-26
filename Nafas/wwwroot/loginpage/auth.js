"use strict";
(function () {
    const words = {
        home:["Return to Homepage","العودة إلى الرئيسية"], welcome:["Welcome back.","مرحبًا بعودتك."],
        welcomeBody:["A space for your wellbeing, at your own pace.","مساحة لعافيتك، على وتيرتك."],
        email:["Email address","البريد الإلكتروني"], emailPlaceholder:["you@example.com","you@example.com"],
        password:["Password","كلمة المرور"], signIn:["Sign in","تسجيل الدخول"], create:["Create account","إنشاء حساب"],
        newHere:["New to Nafas?","جديد على نفَس؟"], haveAccount:["Already have an account?","لديك حساب بالفعل؟"],
        registerBody:["Join Nafas at your own pace.","انضم إلى نفَس على وتيرتك."],
        typeShort:["Account type","نوع الحساب"], detailsShort:["Details","البيانات"], securityShort:["Security","الأمان"],
        choose:["Choose your account type.","اختر نوع حسابك."], details:["Tell us about yourself.","أخبرنا عن نفسك."],
        secure:["Secure your account.","أمّن حسابك."], personal:["Personal User","مستخدم شخصي"],
        personalDesc:["Explore your own wellness tools.","استكشف أدوات العافية الشخصية."],
        family:["Family & Support","الأسرة والدعم"], familyDesc:["Support someone with their consent.","ادعم شخصًا بموافقته."],
        therapist:["Therapist","معالج"], therapistDesc:["Apply for professional access.","تقدّم للحصول على وصول مهني."],
        fullName:["Full name","الاسم الكامل"], continue:["Continue","متابعة"], back:["Back","رجوع"],
        confirm:["Confirm password","تأكيد كلمة المرور"], terms:["I agree to the terms and privacy guidelines.","أوافق على الشروط وإرشادات الخصوصية."],
        policy:["Use 12 to 128 characters, including uppercase and lowercase letters, a number, and a symbol.","استخدم من 12 إلى 128 حرفًا، مع أحرف كبيرة وصغيرة ورقم ورمز."],
        show:["Show","إظهار"], hide:["Hide","إخفاء"], showPassword:["Show password","إظهار كلمة المرور"],
        hidePassword:["Hide password","إخفاء كلمة المرور"], progress:["Registration progress","تقدم التسجيل"],
        nameError:["Enter your full name using at least 2 characters.","أدخل اسمك الكامل بحرفين على الأقل."],
        emailError:["Enter a valid email address.","أدخل بريدًا إلكترونيًا صحيحًا."],
        passwordError:["Enter your password.","أدخل كلمة المرور."],
        policyError:["Use 12–128 characters with uppercase and lowercase letters, a number, and a symbol.","استخدم من 12 إلى 128 حرفًا مع أحرف كبيرة وصغيرة ورقم ورمز."],
        confirmError:["The passwords do not match.","كلمتا المرور غير متطابقتين."],
        termsError:["Please agree to the terms and privacy guidelines.","يرجى الموافقة على الشروط وإرشادات الخصوصية."],
        submitting:["Please wait…","يرجى الانتظار…"]
    };
    const language = () => window.NafasI18n?.getLanguage() === "ar" ? 1 : 0;
    const t = key => words[key]?.[language()] || key;
    const serverText = new WeakMap();
    function render() {
        document.querySelectorAll("[data-auth-text]").forEach(el => el.textContent = t(el.dataset.authText));
        document.querySelectorAll("[data-auth-placeholder]").forEach(el => el.placeholder = t(el.dataset.authPlaceholder));
        document.querySelectorAll(".auth-progress").forEach(el => el.setAttribute("aria-label", t("progress")));
        document.querySelectorAll("[data-auth-toggle]").forEach(button => {
            const visible = document.getElementById(button.dataset.authToggle)?.type === "text";
            button.textContent = t(visible ? "hide" : "show");
            button.setAttribute("aria-label", t(visible ? "hidePassword" : "showPassword"));
        });
        document.querySelectorAll("[data-server-error], .auth-summary li, .auth-error:not([data-client-error])").forEach(el => {
            if (!serverText.has(el)) serverText.set(el, el.textContent);
            const source = serverText.get(el);
            const parts = source.split(" / ");
            if (parts.length === 2) el.textContent = parts[language()];
        });
        document.querySelectorAll("[data-client-error][data-error-key]").forEach(el => el.textContent = t(el.dataset.errorKey));
    }
    function error(input, target, key) {
        if (!target) return;
        target.hidden = !key;
        target.dataset.errorKey = key || "";
        target.textContent = key ? t(key) : "";
        if (key) input.setAttribute("aria-invalid","true"); else input.removeAttribute("aria-invalid");
    }
    function validate(input, registration) {
        if (input.id === "full-name") return input.value.trim().length >= 2 && input.value.trim().length <= 100 ? "" : "nameError";
        if (input.type === "email") return input.value.trim() && input.validity.valid ? "" : "emailError";
        if (input.id === "terms") return input.checked ? "" : "termsError";
        if (input.id === "confirm-password") return input.value && input.value === document.getElementById("password").value ? "" : "confirmError";
        if (input.id === "password" && registration) {
            const v = input.value;
            return v.length >= 12 && v.length <= 128 && /[a-z]/.test(v) && /[A-Z]/.test(v) && /\d/.test(v) && /[^A-Za-z\d]/.test(v) ? "" : "policyError";
        }
        if (input.id === "password") return input.value ? "" : "passwordError";
        return "";
    }
    function check(input, target, registration) {
        const key = validate(input, registration);
        error(input, target, key);
        return !key;
    }
    function lock(form) {
        if (form.dataset.submitting === "true") return false;
        form.dataset.submitting = "true";
        const button = form.querySelector("[data-auth-submit]");
        if (button) {
            button.disabled = true;
            button.setAttribute("aria-busy","true");
            const label = button.querySelector("[data-auth-text]");
            if (label) label.textContent = t("submitting");
        }
        return true;
    }
    document.querySelectorAll("[data-auth-toggle]").forEach(button => button.addEventListener("click", () => {
        const input = document.getElementById(button.dataset.authToggle);
        if (!input) return;
        input.type = input.type === "password" ? "text" : "password";
        button.setAttribute("aria-pressed", String(input.type === "text"));
        render();
    }));
    const login = document.getElementById("login-form");
    if (login) {
        login.noValidate = true;
        login.addEventListener("submit", event => {
            let first;
            for (const [id, target] of [["email","login-email-error"],["password","login-password-error"]]) {
                const input = document.getElementById(id);
                if (!check(input, document.getElementById(target), false) && !first) first = input;
            }
            if (first || !lock(login)) { event.preventDefault(); if (first) first.focus(); }
        });
    }
    window.NafasAuth = { t, error, validate, check, lock, render };
    document.addEventListener("nafas:languagechange", render);
    window.addEventListener("pageshow", () => {
        document.querySelectorAll("[data-auth-form]").forEach(form => {
            delete form.dataset.submitting;
            const button = form.querySelector("[data-auth-submit]");
            if (button) { button.disabled = false; button.removeAttribute("aria-busy"); }
        });
        render();
    });
    render();
}());
