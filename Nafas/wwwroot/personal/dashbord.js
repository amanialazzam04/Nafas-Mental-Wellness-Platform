
document.addEventListener("DOMContentLoaded", function () {
    const welcomeName = document.getElementById("welcome-name");
    const topAvatar = document.getElementById("top-avatar");
    const todayDate = document.getElementById("today-date");
    const currentYear = document.getElementById("current-year");

    const moodOptions = document.getElementById("mood-options");
    const moodMessage = document.getElementById("mood-message");
    const moodSummary = document.getElementById("mood-summary");
    const moodSummaryText = document.getElementById("mood-summary-text");
    const activityCount = document.getElementById("activity-count");
    const feedbackTitle = document.getElementById("feedback-title");
    const moodActions = document.getElementById("mood-actions");
    const moodHistoryList = document.getElementById("mood-history-list");

    const menuButton = document.getElementById("menu-button");
    const sidebar = document.getElementById("sidebar");
    const sidebarOverlay = document.getElementById("sidebar-overlay");
    const logoutButton = document.getElementById("logout-button");

    const now = new Date();

    function updateTodayDate(language) {
        if (!todayDate) return;
        todayDate.textContent = now.toLocaleDateString(language === "ar" ? "ar" : "en", {
            month: "short",
            day: "numeric",
            year: "numeric"
        });
    }
    updateTodayDate(window.NafasPersonalI18n?.getLanguage() || "ar");
    window.addEventListener("nafas:languagechange", function (event) {
        updateTodayDate(event.detail.language);
    });

    if (currentYear) {
        currentYear.textContent = now.getFullYear();
    }

    let activeUser = null;
    try { activeUser = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (error) {}
    const userName = activeUser && activeUser.role === "user" && activeUser.displayName
        ? activeUser.displayName
        : (window.NafasPersonalI18n?.t("Friend") || "Friend");

    if (welcomeName) {
        welcomeName.textContent = userName;
    }

    if (topAvatar) {
        topAvatar.textContent = userName.charAt(0).toUpperCase();
    }

    const moodResponses = {
        Great: {
            title: "It's lovely that you're feeling great.",
            message: "Enjoy this moment and take a little time to appreciate it.",
            summary: "Feeling great", actions: []
        },
        Good: {
            title: "That's good to hear.",
            message: "Keep taking care of yourself. Small moments matter.",
            summary: "Feeling good", actions: [{ label: "Write in Journal", href: "/Personal/Journal", icon: "✎" }]
        },
        Okay: {
            title: "It's okay to feel just okay.",
            message: "Take today one step at a time. You don't need to rush.",
            summary: "Feeling okay", actions: [{ label: "Explore My Wellness", href: "/Personal/Wellness", icon: "✦" }]
        },
        Low: {
            title: "Be gentle with yourself today.",
            message: "You don't have to do everything at once. One small step is enough.",
            summary: "Feeling low", actions: [
                { label: "Talk to AI Support", href: "/Personal/AISupport", icon: "♡" },
                { label: "Explore Wellness Activities", href: "/Personal/Wellness", icon: "✦" }
            ]
        },
        Anxious: {
            title: "Let's take a moment to slow down.",
            message: "Try a slow, comfortable breath. You can take things one step at a time.",
            summary: "Feeling anxious", actions: [
                { label: "Talk to AI Support", href: "/Personal/AISupport", icon: "♡" },
                { label: "Explore Wellness Tips", href: "/Personal/Wellness", icon: "✧" }
            ]
        }
    };

    const moodStorageKey = "nafas.personalMoodCheckins.demo.v1";
    const personalState = window.NafasPersonalState;
    function readMoodHistory() {
        try {
            const entries = JSON.parse(localStorage.getItem(moodStorageKey) || "[]");
            return Array.isArray(entries) ? entries.filter(function (entry) {
                return entry && moodResponses[entry.mood] && entry.timestamp;
            }) : [];
        } catch (error) { return []; }
    }

    function renderMoodHistory() {
        if (!moodHistoryList) return;
        const language = window.NafasPersonalI18n?.getLanguage() || "ar";
        const entries = readMoodHistory().filter(function (entry) {
            return !activeUser || (entry.userEmail && entry.userEmail.toLowerCase() === String(activeUser.email || "").toLowerCase());
        });
        moodHistoryList.textContent = "";
        entries.slice(0, 5).forEach(function (entry) {
            const item = document.createElement("li");
            const mood = document.createElement("strong");
            const date = document.createElement("time");
            mood.textContent = entry.mood;
            date.dateTime = entry.timestamp;
            date.textContent = new Date(entry.timestamp).toLocaleString(language === "ar" ? "ar" : "en", {
                dateStyle: "medium", timeStyle: "short"
            });
            item.append(mood, date);
            moodHistoryList.append(item);
        });
        if (!entries.length) {
            const item = document.createElement("li");
            item.textContent = "No mood check-ins saved yet.";
            moodHistoryList.append(item);
        }
    }

    function renderMoodActions(actions) {
        if (!moodActions) return;
        moodActions.textContent = "";
        moodActions.hidden = !actions.length;
        actions.forEach(function (action, index) {
            const link = document.createElement("a");
            link.className = "mood-action-link " + (index === 0 ? "mood-action-primary" : "mood-action-secondary");
            link.href = action.href;
            const icon = document.createElement("span");
            icon.className = "mood-action-icon";
            icon.setAttribute("aria-hidden", "true");
            icon.textContent = action.icon;
            link.textContent = action.label;
            link.prepend(icon);
            moodActions.append(link);
        });
    }

    function saveMoodCheckin(mood) {
        const entries = readMoodHistory();
        const timestamp = new Date().toISOString();
        let activeUser = null;
        try { activeUser = JSON.parse(sessionStorage.getItem("nafas.activeDemoAccount.v1") || "null"); } catch (error) {}
        const entry = { mood: mood, timestamp: timestamp, userEmail: activeUser && activeUser.role === "user" ? activeUser.email : "" };
        entries.unshift(entry);
        try {
            localStorage.setItem(moodStorageKey, JSON.stringify(entries));
            personalState?.update("moodHistory", [], history => [entry, ...(Array.isArray(history) ? history : [])].slice(0, 500));
        } catch (error) { return false; }
        try {
            if (window.NafasSharing?.saveMood) window.NafasSharing.saveMood(mood);
        } catch (error) { /* Local demo history was saved independently. */ }
        return true;
    }

    function selectMood(mood) {
        if (!moodOptions || !moodResponses[mood]) return;

        const selectedButton = moodOptions.querySelector(
            '[data-mood="' + mood + '"]'
        );

        if (!selectedButton) return;

        moodOptions.querySelectorAll(".mood-option").forEach(function (button) {
            button.classList.remove("selected");
            button.setAttribute("aria-pressed", "false");
        });

        selectedButton.classList.add("selected");
        selectedButton.setAttribute("aria-pressed", "true");

        const response = moodResponses[mood];
        const saved = saveMoodCheckin(mood);

        if (moodSummary) {
            moodSummary.textContent = response.summary;
        }

        if (moodSummaryText) {
            moodSummaryText.textContent = saved
                ? "Mood check-in saved in this browser as local demo data."
                : "Browser storage is unavailable; this check-in was not saved.";
        }

        if (feedbackTitle) {
            feedbackTitle.textContent = response.title;
        }

        if (moodMessage) {
            moodMessage.textContent = response.message;
        }
        renderMoodActions(response.actions);
        renderMoodHistory();
    }

    if (moodOptions) {
        moodOptions.addEventListener("click", function (event) {
            const button = event.target.closest(".mood-option");

            if (button) {
                selectMood(button.dataset.mood);
            }
        });
    }
    renderMoodHistory();
    window.addEventListener("nafas:languagechange", renderMoodHistory);

    function restoreLatestMood() {
        const saved = personalState?.read("moodHistory", []);
        const history = Array.isArray(saved) ? saved : readMoodHistory();
        const latest = history.find(entry => entry && moodResponses[entry.mood]);
        if (!latest) return;
        const response = moodResponses[latest.mood];
        moodSummary.textContent = response.summary;
        moodSummaryText.textContent = "Latest mood check-in saved in this browser.";
        feedbackTitle.textContent = response.title;
        moodMessage.textContent = response.message;
        moodOptions?.querySelectorAll(".mood-option").forEach(button => {
            const selected = button.dataset.mood === latest.mood;
            button.classList.toggle("selected", selected);
            button.setAttribute("aria-pressed", String(selected));
        });
        renderMoodActions(response.actions);
    }
    restoreLatestMood();

    function renderActivityCount() {
        if (!activityCount) return;
        const day = personalState?.localDay();
        const days = personalState?.read("wellnessDays", {});
        const ids = ["water", "movement", "rest", "connection", "enjoyment"];
        const summary = personalState?.progressFor(day && days ? days[day] : null, ids);
        const count = summary?.completed || 0;
        activityCount.textContent = window.NafasPersonalI18n?.t(count + " activities") || (count + " activities");
        const progressText = document.getElementById("dashboard-wellness-progress-text");
        const progressBar = document.getElementById("dashboard-wellness-progress");
        const progressFill = document.getElementById("dashboard-wellness-progress-fill");
        if (progressText) progressText.textContent = count + " of " + (summary?.total || ids.length) + " completed";
        if (progressBar) progressBar.setAttribute("aria-valuenow", String(summary?.percentage || 0));
        if (progressFill) progressFill.style.width = (summary?.percentage || 0) + "%";
    }
    renderActivityCount();
    window.addEventListener("nafas:languagechange", renderActivityCount);
    window.addEventListener("nafas:wellnesschange", renderActivityCount);

    function renderSessionAndSupportSummaries() {
        const list = document.getElementById("dashboard-upcoming-sessions");
        if (list) {
            const now = Date.now();
            const individual = personalState?.read("individualBookings", []);
            const groups = personalState?.read("groupBookings", []);
            const upcoming = [...(Array.isArray(individual) ? individual : []), ...(Array.isArray(groups) ? groups : [])]
                .filter(item => item && item.status === "confirmed" && Number.isFinite(Date.parse(item.startsAt || item.dateTime || "")) && Date.parse(item.startsAt || item.dateTime) > now)
                .sort((a, b) => Date.parse(a.startsAt || a.dateTime) - Date.parse(b.startsAt || b.dateTime)).slice(0, 3);
            list.replaceChildren();
            if (!upcoming.length) {
                const empty = document.createElement("li"); empty.textContent = "No confirmed sessions yet."; list.append(empty);
            }
            upcoming.forEach(item => {
                const row = document.createElement("li");
                const date = new Date(item.startsAt || item.dateTime).toLocaleString(window.NafasPersonalI18n?.getLanguage() === "ar" ? "ar-JO" : "en-US", { dateStyle: "medium", timeStyle: "short" });
                row.textContent = (item.kind === "group" ? "Group · " : "Individual · ") + (item.title || item.therapistName || item.therapist || "Session") + " · " + date;
                list.append(row);
            });
        }
        const support = document.getElementById("dashboard-support-summary");
        if (support) {
            try {
                const records = JSON.parse(localStorage.getItem("nafas.familyConnectionRequests.v1") || "[]");
                const count = (Array.isArray(records) ? records : []).filter(item => item?.status === "accepted" && (item.targetEmail === activeUser?.email || item.ownerEmail === activeUser?.email)).length;
                support.textContent = count ? count + " accepted connection" + (count === 1 ? "" : "s") + ". Sharing is optional and controlled separately." : "No connected people yet. Invitations are optional; sharing stays off until you choose it.";
            } catch (_) { support.textContent = "Manage connections and sharing preferences in your profile."; }
        }
    }
    renderSessionAndSupportSummaries();

    function openSidebar() {
        if (!sidebar || !sidebarOverlay || !menuButton) return;

        sidebar.classList.add("open");
        sidebarOverlay.classList.add("visible");
        menuButton.setAttribute("aria-expanded", "true");
    }

    function closeSidebar() {
        if (!sidebar || !sidebarOverlay || !menuButton) return;

        sidebar.classList.remove("open");
        sidebarOverlay.classList.remove("visible");
        menuButton.setAttribute("aria-expanded", "false");
    }

    if (menuButton) {
        menuButton.addEventListener("click", function () {
            if (sidebar && sidebar.classList.contains("open")) {
                closeSidebar();
            } else {
                openSidebar();
            }
        });
    }

    if (sidebarOverlay) {
        sidebarOverlay.addEventListener("click", closeSidebar);
    }

    if (sidebar) {
        sidebar.querySelectorAll("a").forEach(function (link) {
            link.addEventListener("click", closeSidebar);
        });
    }

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            closeSidebar();
        }
    });

    window.addEventListener("resize", function () {
        if (window.innerWidth > 700) {
            closeSidebar();
        }
    });

    if (logoutButton) {
        logoutButton.addEventListener("click", function (event) {
            const confirmed = window.confirm("Are you sure you want to log out?");

            if (confirmed) {
                try { sessionStorage.removeItem("nafas.activeDemoAccount.v1"); } catch (error) {}
                window.location.href = "/Account/Logout";
            } else {
                event.preventDefault();
            }
        });
    }
});
