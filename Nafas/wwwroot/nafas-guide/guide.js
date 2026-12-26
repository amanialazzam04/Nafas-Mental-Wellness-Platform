"use strict";
(function () {
    const root = document.querySelector("[data-nafas-guide]");
    const content = window.NafasGuideContent;
    if (!root || !content) return;
    const find = selector => root.querySelector(selector);
    const launcher = find(".ng-launcher");
    const personalTrigger = personalTriggerElement();
    function personalTriggerElement() {
        return root.dataset.audience === "personal-dashboard" ? document.querySelector("[data-personal-guide-trigger]") : null;
    }
    const panel = find(".ng-panel");
    const messages = find(".ng-messages");
    const suggestions = find(".ng-suggestions");
    const scroll = find(".ng-scroll");
    const form = find(".ng-form");
    const input = find("#ng-input");
    const send = find(".ng-form button");
    const suggestionToggle = find(".ng-suggestion-toggle");
    const tooltip = find(".ng-tooltip");
    const personal = ["personal-dashboard","personal-ai-support","personal-wellness","personal-journal","personal-sessions","personal-profile","personal-settings","personal-help"].includes(root.dataset.audience);
    const family = root.dataset.audience === "family-dashboard";
    const academy = root.dataset.audience === "family-academy";
    const familyGuidance = root.dataset.audience === "family-guidance";
    const familyPractice = root.dataset.audience === "family-practice";
    const familyOther = Boolean(window.NafasFamilyPortalTopics?.[root.dataset.audience]);
    const therapist = root.dataset.audience === "therapist";
    const admin = root.dataset.audience === "admin";
    const contextual = personal || family || academy || familyGuidance || familyPractice || familyOther || therapist || admin;
    const personalTopics = admin ? (window.NafasAdminGuideTopics || []) : therapist ? (window.NafasTherapistGuideTopics || []) : familyOther ? window.NafasFamilyPortalTopics[root.dataset.audience] : familyPractice ? (window.NafasFamilyPracticeTopics || []) : familyGuidance ? (window.NafasFamilyGuidanceTopics || []) : academy ? (window.NafasAcademyGuideTopics || []) : family ? (window.NafasFamilyGuideTopics || []) : personal ? (window.NafasPersonalGuideTopics || []) : [];
    const allTopics = [...content.topics, ...personalTopics];
    const topics = new Map(allTopics.map(topic => [topic.id, topic]));
    const labels = {
        open: ["Open Nafas Guide", "افتح دليل نفَس"],
        title: ["Nafas Guide", "دليل نفَس"],
        subtitle: ["Your friendly platform assistant", "مساعدك الودود للتعرّف على المنصة"],
        tooltip: ["Ask Nafas Guide", "اسأل دليل نفَس"],
        minimize: ["Minimize", "تصغير"],
        close: ["Close and clear conversation", "إغلاق ومسح المحادثة"],
        language: ["Guide language", "لغة الدليل"],
        log: ["Guide messages", "رسائل الدليل"],
        suggestions: ["Suggested questions", "أسئلة مقترحة"],
        input: ["Your question", "سؤالك"],
        placeholder: ["Ask about Nafas", "اسأل عن نفَس"],
        send: ["Send", "إرسال"],
        note: ["General guidance only. Please avoid sharing private details.", "إرشادات عامة فقط. يُرجى تجنب مشاركة التفاصيل الخاصة."]
    };
    const links = {
        about: [root.dataset.home + "#about", "About Nafas", "عن نفَس"],
        services: [root.dataset.home + "#services", "Explore services", "استكشف الخدمات"],
        how: [root.dataset.home + "#how-it-works", "How it works", "كيف يعمل"],
        roles: [root.dataset.home + "#choose-your-role", "Explore account types", "استكشف أنواع الحسابات"],
        login: [root.dataset.login, "Sign in", "تسجيل الدخول"],
        register: [root.dataset.register, "Create account", "إنشاء حساب"],
        urgent: [root.dataset.urgent, "Public urgent support page", "صفحة الدعم العاجل العامة"]
    };
    if (personal) Object.assign(links, {
        dashboard: ["/Personal/Dashboard", "Dashboard", "لوحة التحكم"],
        mood: ["/Personal/Dashboard#daily-checkin", "Record a mood", "سجّل المزاج"],
        journal: ["/Personal/Journal", "Daily Journal", "اليوميات اليومية"],
        wellness: ["/Personal/Wellness", "Daily Wellness", "العافية اليومية"],
        sessions: ["/Personal/Session", "Sessions & Support", "الجلسات والدعم"],
        network: ["/Personal/Profile#family-connections", "Support Network", "شبكة الدعم"],
        subscription: ["/Personal/Profile#subscription", "Subscription settings", "إعدادات الاشتراك"],
        help: ["/Shared/HelpSupport", "Help & Support", "المساعدة والدعم"]
    });
    if (root.dataset.audience === "personal-ai-support") Object.assign(links, {
        aiModes: ["/Personal/AISupport#ai-sidebar-content", "Support modes", "أنماط الدعم"],
        aiComposer: ["/Personal/AISupport#message-input", "Message composer", "حقل الرسالة"],
        aiHistory: ["/Personal/AISupport#ai-history-title", "Conversation history", "سجل المحادثات"],
        aiPrivacy: ["/Personal/AISupport#ai-privacy", "Privacy and consent", "الخصوصية والموافقة"],
        aiSafety: ["/Personal/AISupport#safety-guidance", "Safety guidance", "إرشادات السلامة"]
    });
    if (root.dataset.audience === "personal-wellness") Object.assign(links, {
        wellMood: ["/Personal/Wellness#wellness-mood", "Mood check-in", "تسجيل المزاج"],
        wellHistory: ["/Personal/Wellness#wellness-history", "Personal history", "السجل الشخصي"],
        wellDates: ["/Personal/Wellness#wellness-dates", "Date filters", "تصفية التواريخ"],
        wellBreath: ["/Personal/Wellness#wellness-breathing", "Breathing break", "استراحة التنفس"],
        wellTasks: ["/Personal/Wellness#wellness-tasks", "Daily self-care", "العناية اليومية"]
    });
    if (root.dataset.audience === "personal-journal") Object.assign(links, {
        journalWrite: ["/Personal/Journal#journal-writing", "Journal editor", "محرر اليومية"],
        journalPrompts: ["/Personal/Journal#journal-prompts", "Writing prompts", "اقتراحات الكتابة"],
        journalArchive: ["/Personal/Journal#journal-archive", "Journal archive", "أرشيف اليوميات"],
        journalPrivacy: ["/Personal/Journal#journal-privacy", "Journal privacy", "خصوصية اليوميات"]
    });
    if (root.dataset.audience === "personal-sessions") Object.assign(links, {
        therapists: ["/Personal/Session?section=therapists", "Therapist directory", "دليل المعالجين"],
        groups: ["/Personal/Session?section=groups", "Group support", "الدعم الجماعي"],
        bookings: ["/Personal/Session?section=bookings", "My sessions", "جلساتي"],
        sessionUrgent: ["/Personal/Session#safety-support", "Urgent support", "الدعم العاجل"]
    });
    if (["personal-profile","personal-settings","personal-help"].includes(root.dataset.audience)) Object.assign(links, {
        profile: ["/Personal/Profile#personal-information", "Personal information", "المعلومات الشخصية"],
        connections: ["/Personal/Profile#family-connections", "Support network", "شبكة الدعم"],
        settings: ["/Personal/Profile?section=settings", "Settings", "الإعدادات"],
        privacy: ["/Personal/Profile?section=settings#privacy-consent", "Privacy and consent", "الخصوصية والموافقة"],
        subscription: ["/Personal/Profile#subscription", "Subscription", "الاشتراك"],
        help: ["/Shared/HelpSupport#contact-support", "Contact support", "التواصل مع الدعم"],
        faq: ["/Shared/HelpSupport#faq", "Frequently asked questions", "الأسئلة الشائعة"]
    });
    if (family || academy || familyGuidance || familyPractice || familyOther) Object.assign(links, {
        familyHome: ["/Family/Dashboard", "Family Dashboard", "لوحة العائلة"],
        familyConnections: ["/Family/MyLovedOnes", "My Loved Ones", "أحبائي"],
        familyAcademy: ["/Family/Academy", "Mental Health Academy", "أكاديمية الصحة النفسية"],
        familySessions: ["/Family/Consultations", "Family Consultations", "الاستشارات العائلية"],
        familySafety: ["/Family/HelpSafety", "Safety guidance", "إرشادات السلامة"]
    });
    if (familyGuidance || familyPractice || familyOther) Object.assign(links, {
        familyPractice: ["/Family/PracticeConversations", "Practice Conversations", "تدريب المحادثات"],
        familyGuidance: ["/Family/SupportGuidance", "Family Guidance", "إرشاد العائلة"]
    });
    if (familyOther) Object.assign(links, {
        familyLearning: ["/Family/Learning", "Learning & Practice", "التعلّم والتدريب"],
        familyCaregiver: ["/Family/CaregiverWellbeing", "Caregiver Wellbeing", "العناية بمقدم الدعم"],
        familyProfile: ["/Family/ProfileSettings", "Profile & Settings", "الملف والإعدادات"],
        familyHelp: ["/Family/HelpSupport", "Help & Support", "المساعدة والدعم"]
    });
    if (therapist) Object.assign(links, {
        thProfile: ["/Therapist/ProfileSettings", "Professional Profile", "الملف المهني"],
        thPrices: ["/Therapist/ProfileSettings#consultation-prices", "Consultation Prices", "أسعار الاستشارات"],
        thAppointments: ["/Therapist/ConsultationsRequests", "Appointments", "المواعيد"],
        thGroups: ["/Therapist/GroupSessions#create-group", "Group Sessions", "الجلسات الجماعية"],
        thFollow: ["/Therapist/AlertsFollowUp", "Alerts & Follow-up", "التنبيهات والمتابعة"],
        thEarnings: ["/Therapist/Earnings", "Earnings & Payments", "الأرباح والمدفوعات"]
    });
    let language = (therapist ? window.TherapistI18n?.lang() : (family || academy || familyGuidance || familyPractice || familyOther) ? window.NafasFamilyI18n?.getLanguage() || document.documentElement.dataset.preferredLanguage : personal ? window.NafasPersonalI18n?.getLanguage() : window.NafasI18n?.getLanguage()) === "ar" ? "ar" : "en";
    let initialized = false;
    let closing = false;
    let suggestionsOpen = true;
    let languageTimer = 0;
    const suggestionOptions = therapist ? [] : [
        ["about", "Explore Nafas", "استكشف نفَس", ["M12 3 3 12l9 9 9-9-9-9Z", "M15 9l-2 4-4 2 2-4 4-2Z"]],
        ["roles", "Find the right account", "اختر الحساب المناسب", ["M16 20v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2", "M14 7a4 4 0 1 1-8 0 4 4 0 0 1 8 0Zm3 7a4 4 0 0 1 3 4v2"]],
        ["wellbeing", "Wellbeing tips", "نصائح للعافية", ["M20 4c-9 0-15 3-15 10a6 6 0 0 0 6 6c7 0 10-7 9-16Z", "M4 21c3-5 7-9 13-13"]],
        ["professional", "Professional support", "الدعم المهني", ["M12 21s-9-5-9-11a5 5 0 0 1 9-3 5 5 0 0 1 9 3c0 6-9 11-9 11Z"]],
        ["register", "Create an account", "إنشاء حساب", ["M14 8a4 4 0 1 1-8 0 4 4 0 0 1 8 0ZM3 20v-2a5 5 0 0 1 5-5h4", "M18 13v8m-4-4h8"]],
        ["family", "Support a loved one", "دعم شخص قريب", ["M12 20s-7-4-7-9a4 4 0 0 1 7-2 4 4 0 0 1 7 2c0 5-7 9-7 9Z", "M3 5h4m-2-2v4m13-4v4m-2-2h4"]]
    ];
    if (contextual) personalTopics.forEach(topic => {
        suggestionOptions.push([topic.id, topic.question[0], topic.question[1], ["M4 5h16v14H4zM8 9h8m-8 4h5"]]);
    });
    function icon(paths) {
        const ns = "http://www.w3.org/2000/svg";
        const svg = document.createElementNS(ns, "svg");
        svg.setAttribute("viewBox", "0 0 24 24");
        svg.setAttribute("aria-hidden", "true");
        paths.forEach(d => {
            const path = document.createElementNS(ns, "path");
            path.setAttribute("d", d);
            svg.append(path);
        });
        return svg;
    }
    function mark() {
        const avatar = document.createElement("span");
        avatar.className = "ng-avatar";
        avatar.setAttribute("aria-hidden", "true");
        avatar.append(find(".ng-brand-mark svg").cloneNode(true));
        return avatar;
    }
    function syncSuggestions() {
        suggestions.hidden = !suggestionsOpen;
        suggestionToggle.hidden = !messages.querySelector(".ng-user");
        suggestionToggle.setAttribute("aria-expanded", String(suggestionsOpen));
    }
    function updateSend() { send.disabled = !input.value.trim(); }
    function hideTooltip() { tooltip.hidden = true; }
    const index = lang => lang === "ar" ? 1 : 0;
    const normalize = value => value.toLowerCase().normalize("NFKC")
        .replace(/[\u064B-\u065F\u0670ـ]/g, "").replace(/[أإآٱ]/g, "ا")
        .replace(/ى/g, "ي").replace(/ة/g, "ه").replace(/[^\p{L}\p{N}\s]/gu, " ")
        .replace(/\s+/g, " ").trim();
    const languageOf = value => /[\u0600-\u06ff]/.test(value) ? "ar" : "en";
    function match(value) {
        const normalized = normalize(value);
        if (!normalized) return null;
        const matches = topic => topic.match.map(normalize)
            .filter(phrase => phrase && normalized.includes(phrase))
            .reduce((score, phrase) => Math.max(score, phrase.length), 0);
        // Safety topics take precedence over ordinary navigation matches.
        for (const topic of allTopics.filter(topic => topic.priority)) {
            if (matches(topic)) {
                if (topic.id === "privacy" && root.dataset.audience === "personal-ai-support" &&
                    !["password","private journal","share my data","بياناتي","كلمه المرور","مذكراتي الخاصه"].some(p => normalized.includes(normalize(p)))) {
                    const consent = personalTopics.find(t => t.id === "ai-consent");
                    if (consent && matches(consent)) return consent;
                }
                return topic;
            }
        }
        if (contextual) {
            const ranked = personalTopics.map(topic => ({ topic, score: matches(topic) }))
                .sort((a, b) => b.score - a.score);
            if (ranked[0]?.score) return ranked[0].topic;
        }
        let best = null, score = 0;
        for (const topic of allTopics.filter(topic => !topic.priority)) {
            const current = matches(topic);
            if (current > score) { best = topic; score = current; }
        }
        return best;
    }
    function scrollToEnd() { scroll.scrollTop = scroll.scrollHeight; }
    function addMessage(kind, text, lang, topic) {
        const item = document.createElement("div");
        item.className = "ng-message ng-" + kind;
        item.lang = lang;
        item.dir = lang === "ar" ? "rtl" : "ltr";
        if (topic) item.dataset.topic = topic.id;
        else if (kind === "answer") item.dataset.answer = "fallback";
        const paragraph = document.createElement("p");
        paragraph.textContent = text;
        const bubble = document.createElement("div");
        bubble.className = "ng-bubble";
        if (kind === "answer") item.append(mark());
        bubble.append(paragraph);
        item.append(bubble);
        if (topic?.links.length) {
            const list = document.createElement("div");
            list.className = "ng-message-links";
            topic.links.forEach(key => {
                const link = links[key];
                if (!link?.[0]) return;
                const anchor = document.createElement("a");
                anchor.href = link[0];
                anchor.dataset.link = key;
                anchor.textContent = link[index(lang) + 1];
                list.append(anchor);
            });
            bubble.append(list);
        }
        messages.append(item);
        scrollToEnd();
        return item;
    }
    function answer(question, topic, lang) {
        suggestionsOpen = false;
        addMessage("user", question, lang);
        addMessage("answer", (topic ? topic.answer : content.fallback)[index(lang)], lang, topic);
        syncSuggestions();
        scrollToEnd();
    }
    function render() {
        root.lang = language;
        root.dir = language === "ar" ? "rtl" : "ltr";
        const i = index(language);
        root.querySelectorAll("[data-ng-label]").forEach(el => { el.textContent = labels[el.dataset.ngLabel][i]; });
        launcher.setAttribute("aria-label", labels.open[i]);
        find("[data-ng-minimize]").setAttribute("aria-label", labels.minimize[i]);
        find("[data-ng-close]").setAttribute("aria-label", labels.close[i]);
        find(".ng-language").setAttribute("aria-label", labels.language[i]);
        messages.setAttribute("aria-label", labels.log[i]);
        suggestions.setAttribute("aria-label", labels.suggestions[i]);
        input.placeholder = labels.placeholder[i];
        send.setAttribute("aria-label", labels.send[i]);
        root.querySelectorAll("[data-ng-language]").forEach(button => {
            button.setAttribute("aria-pressed", String(button.dataset.ngLanguage === language));
        });
        suggestions.replaceChildren();
        suggestionOptions.forEach(([id, en, ar, paths]) => {
            const topic = topics.get(id);
            const button = document.createElement("button");
            button.type = "button";
            const label = document.createElement("span");
            label.textContent = i ? ar : en;
            button.append(icon(paths), label);
            button.addEventListener("click", () => {
                answer(topic.question[index(language)], topic, language);
                messages.lastElementChild.tabIndex = -1;
                messages.lastElementChild.focus({ preventScroll: true });
            });
            suggestions.append(button);
        });
        syncSuggestions();
        window.NafasGuideFeatures?.setLanguage(language);
        messages.querySelectorAll(".ng-answer:not([data-ng-dynamic])").forEach(item => {
            const topic = topics.get(item.dataset.topic);
            item.lang = language;
            item.dir = root.dir;
            item.querySelector("p").textContent = (topic ? topic.answer : content.fallback)[i];
            item.querySelectorAll("[data-link]").forEach(anchor => {
                anchor.textContent = links[anchor.dataset.link][i + 1];
            });
        });
        const welcome = messages.querySelector("[data-welcome]");
        if (welcome) {
            welcome.lang = language;
            welcome.dir = root.dir;
            welcome.querySelector("p").textContent = content.welcome[i];
        }
    }
    function open() {
        if (closing) return;
        hideTooltip();
        panel.hidden = false;
        launcher.hidden = true;
        launcher.setAttribute("aria-expanded", "true");
        personalTrigger?.setAttribute("aria-expanded", "true");
        if (!initialized) {
            addMessage("answer", content.welcome[index(language)], language);
            const welcome = messages.lastElementChild;
            delete welcome.dataset.answer;
            welcome.dataset.welcome = "";
            initialized = true;
        }
        find("#ng-title").focus();
        scrollToEnd();
    }
    function dismiss(clear) {
        if (closing) return;
        closing = true;
        const finish = () => {
            panel.hidden = true;
            panel.classList.remove("ng-closing");
            launcher.hidden = false;
            launcher.setAttribute("aria-expanded", "false");
            personalTrigger?.setAttribute("aria-expanded", "false");
            if (clear) {
                window.dispatchEvent(new Event("nafas:guide-close"));
                messages.replaceChildren();
                input.value = "";
                initialized = false;
                suggestionsOpen = true;
                syncSuggestions();
                updateSend();
            }
            closing = false;
            (personalTrigger || launcher).focus();
        };
        if (window.matchMedia("(prefers-reduced-motion: reduce)").matches ||
            document.documentElement.dataset.authMotion === "paused") {
            finish();
        } else {
            panel.classList.add("ng-closing");
            window.setTimeout(finish, 180);
        }
    }
    launcher.addEventListener("click", open);
    personalTrigger?.addEventListener("click", () => panel.hidden ? open() : dismiss(false));
    launcher.addEventListener("pointerenter", hideTooltip);
    launcher.addEventListener("focus", hideTooltip);
    suggestionToggle.addEventListener("click", () => {
        suggestionsOpen = !suggestionsOpen;
        syncSuggestions();
        if (suggestionsOpen) scrollToEnd();
    });
    input.addEventListener("input", updateSend);
    find("[data-ng-minimize]").addEventListener("click", () => dismiss(false));
    find("[data-ng-close]").addEventListener("click", () => dismiss(true));
    panel.addEventListener("keydown", event => {
        if (event.key === "Escape") { event.preventDefault(); dismiss(false); }
    });
    root.querySelectorAll("[data-ng-language]").forEach(button => {
        button.addEventListener("click", () => {
            if (language === button.dataset.ngLanguage) return;
            language = button.dataset.ngLanguage;
            render();
            scroll.classList.remove("ng-language-changing");
            void scroll.offsetWidth;
            scroll.classList.add("ng-language-changing");
            window.clearTimeout(languageTimer);
            languageTimer = window.setTimeout(() => scroll.classList.remove("ng-language-changing"), 180);
        });
    });
    document.addEventListener("nafas:languagechange", event => {
        language = event.detail.language === "ar" ? "ar" : "en";
        render();
    });
    if (personal) window.addEventListener("nafas:languagechange", event => {
        language = event.detail.language === "ar" ? "ar" : "en";
        render();
    });
    if (family || academy || familyGuidance || familyPractice || familyOther) window.addEventListener("nafas:language-change", event => {
        language = event.detail.language === "ar" ? "ar" : "en";
        render();
    });
    window.addEventListener("pagehide", () => {
        window.dispatchEvent(new Event("nafas:guide-close"));
        messages.replaceChildren();
        input.value = "";
        initialized = false;
        suggestionsOpen = true;
        syncSuggestions();
        updateSend();
        hideTooltip();
        panel.hidden = true;
        launcher.hidden = false;
        launcher.setAttribute("aria-expanded", "false");
        personalTrigger?.setAttribute("aria-expanded", "false");
    });
    form.addEventListener("submit", event => {
        event.preventDefault();
        const question = input.value.trim();
        if (!question) return;
        const lang = /[\u0600-\u06ffA-Za-z]/.test(question) ? languageOf(question) : language;
        const topic = match(question);
        if (!window.NafasGuideFeatures?.handle(question, lang, topic, addMessage))
            answer(question, topic, lang);
        input.value = "";
        updateSend();
        input.focus();
    });
    render();
    updateSend();
    if (!personal && !window.matchMedia("(prefers-reduced-motion: reduce)").matches &&
        document.documentElement.dataset.authMotion !== "paused") {
        try {
            if (!sessionStorage.getItem("nafas.guideWelcomeShown.v1")) {
                sessionStorage.setItem("nafas.guideWelcomeShown.v1", "true");
                tooltip.hidden = false;
                window.setTimeout(hideTooltip, 4500);
            }
        } catch (error) {}
    }
}());
