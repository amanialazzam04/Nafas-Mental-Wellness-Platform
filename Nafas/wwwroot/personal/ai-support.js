document.addEventListener("DOMContentLoaded", function () {
    const byId = function (id) { return document.getElementById(id); };
    const chatMessages = byId("chat-messages");
    const welcomeMessage = byId("welcome-message");
    const suggestionList = byId("suggestion-list");
    const messageInput = byId("message-input");
    const chatForm = byId("chat-form");
    const inputStatus = byId("input-status");
    const conversationList = byId("conversation-list");
    const newChatButton = byId("new-chat-button");
    const activeModeIndicator = byId("active-mode-indicator");
    const activeModeName = byId("active-mode-name");
    const assistantAvatar = byId("assistant-avatar");
    const assistantName = byId("assistant-name");
    const assistantDescription = byId("assistant-description");
    const imageInput = byId("image-input");
    const pdfInput = byId("pdf-input");
    const chooseImageButton = byId("choose-image-button");
    const choosePdfButton = byId("choose-pdf-button");
    const takePhotoButton = byId("take-photo-button");
    const attachmentPreview = byId("attachment-preview");
    const attachmentPreviewImage = byId("attachment-preview-image");
    const attachmentPreviewName = byId("attachment-preview-name");
    const removeAttachmentButton = byId("remove-attachment");
    const pdfPreview = byId("pdf-preview");
    const pdfPreviewName = byId("pdf-preview-name");
    const pdfPreviewSize = byId("pdf-preview-size");
    const removePdfButton = byId("remove-pdf");
    const cameraPanel = byId("camera-panel");
    const cameraPreview = byId("camera-preview");
    const captureCameraButton = byId("capture-camera");
    const stopCameraButton = byId("stop-camera");
    const voiceButton = byId("voice-input-button");
    const voicePanel = byId("voice-recording-panel");
    const recordingLabel = byId("recording-label");
    const stopRecordingButton = byId("stop-recording");
    const menuButton = byId("menu-button");
    const sidebar = byId("sidebar");
    const sidebarOverlay = byId("sidebar-overlay");
    const logoutButton = byId("logout-button");
    const currentYear = byId("current-year");
    const personalState = window.NafasPersonalState;

    const modes = {
        emotional: { name: "Emotional Support", icon: "♡", suggestions: ["I've had a difficult day", "I feel overwhelmed", "I just need someone to listen"] },
        educational: { name: "Psychoeducation", icon: "✳", suggestions: ["What is stress?", "Why do I feel anxious?", "Tell me about depression"] },
        routine: { name: "Routine Coach", icon: "☼", suggestions: ["Help me organize my day", "I have no motivation", "Give me a simple daily plan"] }
    };
    const exampleReplies = {
        emotional: "I'm here to listen. What would you like to talk about?",
        emotionalDifficult: "I'm sorry things feel difficult right now. You don't have to explain everything at once. What has been weighing on you the most?",
        emotionalThanks: "Thank you for sharing that with me. Your feelings matter. Would you like to tell me a little more about what happened?",
        stress: "Stress is a response to pressure or challenges. It can affect thoughts, feelings, and the body. Taking a break, slow breathing, and talking to someone you trust may help. What would you like to know about stress?",
        depression: "Depression can affect mood, energy, sleep, and daily activities. Feeling this way does not mean you have to manage it alone. A qualified mental health professional can help assess your situation and discuss support options.",
        anxiety: "Anxiety is the body's response to a perceived threat or uncertainty. It can affect thoughts and physical sensations. If it is persistent or affecting daily life, a qualified professional can help.",
        education: "Mental wellness is affected by many factors, and each person's experience is different. What part would you like to understand better?",
        routine: "Let's start with one small step. You could drink some water, open a window, or spend five minutes on a simple task. Which one feels manageable right now?",
        image: "Your image is shown in this local demo only. It is not sent to an AI service or analyzed.",
        pdf: "Your PDF is listed in this local demo only. Its contents are not opened, sent, or analyzed.",
        safety: "I appreciate you sharing this. This demo cannot assess your safety or contact anyone. If you may act on these thoughts or are in immediate danger, contact local emergency services or someone you trust now."
    };
    const demoSuggestions = ["I've had a difficult day", "What is stress?", "Help me plan one small task"];

    let selectedAttachment = null;
    let selectedPreviewUrl = null;
    let cameraStream = null;
    let microphoneStream = null;
    let mediaRecorder = null;
    let isRecording = false;
    const storedConversationData = personalState?.read("aiConversations", {}) || {};
    const storedBuckets = storedConversationData.modes || {};
    const conversations = [
        ...(Array.isArray(storedBuckets.emotional) ? storedBuckets.emotional : []),
        ...(Array.isArray(storedBuckets.educational) ? storedBuckets.educational : []),
        ...(Array.isArray(storedBuckets.routine) ? storedBuckets.routine : []),
        ...(Array.isArray(storedConversationData.unassigned) ? storedConversationData.unassigned : [])
    ].map(conversation => ({ ...conversation, messages: (Array.isArray(conversation.messages) ? conversation.messages : []).map(message => ({
        ...message,
        attachment: message.attachment ? { type: message.attachment.type, name: message.attachment.name || "Attachment", size: message.attachment.size || 0, file: null, previewUrl: null } : null
    })) }));
    let currentConversationId = storedConversationData.currentConversationId || null;

    function persistConversations() {
        if (!personalState?.userId()) return false;
        const safe = conversations.map(conversation => ({
            id: conversation.id, title: conversation.title, mode: conversation.mode, createdAt: conversation.createdAt,
            messages: conversation.messages.map(message => ({
                sender: message.sender, text: message.text,
                attachment: message.attachment ? { type: message.attachment.type, name: message.attachment.name || "Attachment", size: message.attachment.size || 0 } : null
            }))
        }));
        const modes = personalState.groupConversationsByMode(safe);
        const unassigned = safe.filter(conversation => !conversation.mode);
        const saved = personalState.write("aiConversations", { schemaVersion: 1, modes, unassigned, currentConversationId });
        if (inputStatus) inputStatus.textContent = saved ? "Conversation saved locally for this demo account. Browser storage is not encrypted." : "Conversation could not be saved in this browser.";
        return saved;
    }

    function currentLanguage() {
        return window.NafasPersonalI18n?.getLanguage() || "ar";
    }
    function translate(key) {
        return window.NafasPersonalI18n?.t(key) || key;
    }
    function dateLabel(date) {
        return new Date(date).toLocaleDateString(currentLanguage() === "ar" ? "ar" : "en", { month: "short", day: "numeric", year: "numeric" });
    }
    function formatSize(bytes) {
        const locale = currentLanguage() === "ar" ? "ar" : "en";
        if (bytes < 1024 * 1024) return Math.max(1, Math.round(bytes / 1024)).toLocaleString(locale) + (locale === "ar" ? " كيلوبايت" : " KB");
        return (bytes / (1024 * 1024)).toLocaleString(locale, { maximumFractionDigits: 1 }) + (locale === "ar" ? " ميغابايت" : " MB");
    }
    function makeConversation() {
        return { id: "chat-" + Date.now() + "-" + Math.random().toString(36).slice(2, 7), title: "", createdAt: new Date().toISOString(), messages: [], mode: null };
    }
    function activeConversation() {
        return conversations.find(function (conversation) { return conversation.id === currentConversationId; });
    }
    function modeFor(message) {
        const text = normalize(message);
        if (/(organize|organise|routine|plan my|daily plan|one small task|motivation|to do|schedule|خطة|روتين|انظم|أنظم|مهمة|حافز|جدول يومي)/i.test(text)) return "routine";
        if (/(what is|explain|why do i feel|stress|anxiety|anxious|depression|mental health|psychoeducation|ما هو|ما هي|اشرح|لماذا اشعر|التوتر|القلق|الاكتئاب|الصحة النفسية)/i.test(text)) return "educational";
        return "emotional";
    }
    function normalize(value) {
        return (value || "").toLocaleLowerCase().normalize("NFKC")
            .replace(/[\u064B-\u065F\u0670\u0640]/g, "")
            .replace(/[أإآ]/g, "ا").replace(/ى/g, "ي").replace(/ة/g, "ه")
            .replace(/[^\p{L}\p{N}'’]+/gu, " ").replace(/\s+/g, " ").trim();
    }
    function isDirectSafetyExample(message) {
        const text = normalize(message);
        const negated = /\b(?:i do not|i don't|i am not|i'm not|never)\b.{0,45}\b(?:want to die|hurt myself|kill myself|end my life|suicidal)\b/.test(text) ||
            /\b(?:not|never)\b.{0,30}\b(?:thinking about suicide|going to hurt myself)\b/.test(text) ||
            /(?:لا اريد|ما بدي|لا افكر|مش بفكر|لن اؤذي|ما رح اؤذي).{0,35}(?:انتحر|اموت|اذي نفسي|انهي حياتي)/.test(text);
        if (negated) return false;
        return /(?:^|[.!?]\s*)i (?:want to|plan to|am going to|might|will) (?:kill myself|hurt myself|end my life)\b/.test(text) ||
            /(?:^|[.!?]\s*)i (?:am thinking about suicide|feel suicidal|can't keep myself safe|cannot keep myself safe)\b/.test(text) ||
            /(?:^|[.!?]\s*)(?:انا\s*)?(?:اريد الانتحار|اريد انتحر|سوف انتحر|رح انتحر|سانهي حياتي|افكر في الانتحار|افكر بالانتحار|اريد ان اؤذي نفسي|بدي اؤذي نفسي|لا استطيع الحفاظ على سلامتي)/.test(text);
    }
    function responseFor(message, mode) {
        const text = normalize(message);
        if (mode === "routine") return exampleReplies.routine;
        if (mode === "educational") {
            if (/stress|التوتر|توتر/.test(text)) return exampleReplies.stress;
            if (/depression|الاكتئاب|اكتئاب/.test(text)) return exampleReplies.depression;
            if (/anxious|anxiety|القلق|قلق/.test(text)) return exampleReplies.anxiety;
            return exampleReplies.education;
        }
        if (/sad|overwhelmed|lonely|difficult|حزين|حزينه|زعلان|مضايق|تعبان|وحيد/.test(text)) return exampleReplies.emotionalDifficult;
        return exampleReplies.emotionalThanks;
    }
    function updateMode(mode) {
        const conversation = activeConversation();
        if (!conversation || !mode || !modes[mode]) return;
        conversation.mode = mode;
        if (activeModeIndicator) activeModeIndicator.hidden = false;
        if (activeModeName) activeModeName.textContent = modes[mode].name;
        if (assistantName) assistantName.textContent = modes[mode].name;
        if (assistantAvatar) assistantAvatar.textContent = modes[mode].icon;
        if (assistantDescription) assistantDescription.textContent = "Example-based mode · not live AI";
    }
    function updateSuggestions() {
        if (!suggestionList) return;
        suggestionList.replaceChildren();
        demoSuggestions.forEach(function (suggestion) {
            const button = document.createElement("button");
            button.type = "button";
            button.className = "suggestion-chip";
            button.textContent = suggestion;
            button.addEventListener("click", function () { sendMessage(suggestion); });
            suggestionList.append(button);
        });
    }
    function renderMessage(message) {
        const wrapper = document.createElement("div");
        wrapper.className = "chat-message " + message.sender;
        const label = document.createElement("span");
        label.className = "message-label";
        label.textContent = message.sender === "user" ? "You" : "Nafas Support";
        const bubble = document.createElement("div");
        bubble.className = "message-bubble";
        bubble.textContent = message.text;
        if (message.sender === "user") bubble.dataset.i18nIgnore = "";
        if (message.attachment?.type === "image") {
            const attachment = document.createElement("div");
            attachment.className = "message-attachment";
            if (message.attachment.file && !message.attachment.previewUrl) message.attachment.previewUrl = URL.createObjectURL(message.attachment.file);
            if (message.attachment.previewUrl) {
                const image = document.createElement("img");
                image.src = message.attachment.previewUrl;
                image.alt = "Image attached in this local demo";
                attachment.append(image);
            } else {
                const fileLabel = document.createElement("strong");
                fileLabel.textContent = message.attachment.name || "Image attachment";
                attachment.append(fileLabel);
            }
            const note = document.createElement("small");
            note.textContent = "Local attachment label only. Image content was not retained or analyzed.";
            attachment.append(note);
            bubble.append(attachment);
        } else if (message.attachment?.type === "pdf") {
            const attachment = document.createElement("div");
            attachment.className = "message-pdf-attachment";
            const name = document.createElement("strong");
            name.textContent = message.attachment.file?.name || message.attachment.name || "PDF attachment";
            name.dataset.i18nIgnore = "";
            const size = document.createElement("small");
            size.textContent = formatSize(message.attachment.file?.size || message.attachment.size || 0);
            const note = document.createElement("small");
            note.textContent = "PDF listed locally; contents are not analyzed.";
            attachment.append(name, size, note);
            bubble.append(attachment);
        }
        wrapper.append(label, bubble);
        chatMessages.append(wrapper);
    }
    function renderCurrentConversation() {
        const conversation = activeConversation();
        if (!conversation || !chatMessages) return;
        chatMessages.replaceChildren();
        if (!conversation.messages.length && welcomeMessage) chatMessages.append(welcomeMessage);
        conversation.messages.forEach(renderMessage);
        chatMessages.scrollTop = chatMessages.scrollHeight;
        if (conversation.mode) updateMode(conversation.mode);
        else {
            if (activeModeIndicator) activeModeIndicator.hidden = true;
            if (assistantName) assistantName.textContent = "Nafas Support";
            if (assistantAvatar) assistantAvatar.textContent = "♡";
            if (assistantDescription) assistantDescription.textContent = "Example-based replies · no live AI service";
        }
        renderConversationList();
    }
    function renderConversationList() {
        if (!conversationList) return;
        conversationList.replaceChildren();
        conversations.slice().reverse().forEach(function (conversation) {
            const row = document.createElement("div");
            row.className = "history-item" + (conversation.id === currentConversationId ? " active" : "");
            const open = document.createElement("button");
            open.type = "button";
            open.className = "history-open-button";
            open.setAttribute("aria-label", "Open conversation");
            const title = document.createElement("strong");
            title.textContent = (conversation.mode ? modes[conversation.mode].name + " · " : "") + (conversation.title || "New conversation");
            if (conversation.title) title.dataset.i18nIgnore = "";
            const date = document.createElement("small");
            date.textContent = dateLabel(conversation.createdAt);
            open.append(title, date);
            open.addEventListener("click", function () {
                currentConversationId = conversation.id;
                persistConversations();
                renderCurrentConversation();
            });
            const remove = document.createElement("button");
            remove.type = "button";
            remove.className = "history-delete-button";
            remove.textContent = "×";
            remove.title = "Delete conversation";
            remove.setAttribute("aria-label", "Delete conversation");
            remove.addEventListener("click", function () { deleteConversation(conversation.id); });
            row.append(open, remove);
            conversationList.append(row);
        });
    }
    function deleteConversation(id) {
        if (!window.confirm(translate("Delete this demo conversation? This cannot be undone."))) return;
        const index = conversations.findIndex(function (conversation) { return conversation.id === id; });
        if (index < 0) return;
        releaseConversation(conversations[index]);
        conversations.splice(index, 1);
        if (currentConversationId === id) {
            if (!conversations.length) conversations.push(makeConversation());
            currentConversationId = conversations[conversations.length - 1].id;
            clearSelectedAttachment();
            renderCurrentConversation();
        } else renderConversationList();
        persistConversations();
        if (inputStatus) inputStatus.textContent = "Conversation removed from this browser.";
    }
    function releaseConversation(conversation) {
        conversation.messages.forEach(function (message) {
            if (message.attachment?.previewUrl) URL.revokeObjectURL(message.attachment.previewUrl);
        });
    }
    function shortTitle(value) {
        const clean = value.replace(/\s+/g, " ").trim();
        return clean.length > 34 ? clean.slice(0, 33).trimEnd() + "…" : (clean || "New conversation");
    }
    function sendMessage(value, attachment) {
        const text = (value || "").trim();
        if ((!text && !attachment) || !chatMessages) return;
        let conversation = activeConversation();
        if (!conversation) return;
        if (welcomeMessage?.isConnected) welcomeMessage.remove();
        let mode = modeFor(text);
        if (!conversation.mode) conversation.mode = mode;
        else if (text && mode !== conversation.mode) {
            const accepted = window.confirm("Mode selection is a simple demo. This message may fit " + modes[mode].name + ". Start a new conversation in that mode? The current conversation will be kept.");
            if (accepted) {
                conversation = makeConversation();
                conversation.mode = mode;
                conversations.push(conversation);
                currentConversationId = conversation.id;
            } else mode = conversation.mode;
        } else mode = conversation.mode;
        mode = conversation.mode;
        updateMode(mode);
        if (!conversation.title && text) conversation.title = shortTitle(text);
        const userMessage = { text: text, sender: "user", attachment: attachment ? { type: attachment.type, name: attachment.file.name, size: attachment.file.size, file: attachment.file, previewUrl: null } : null };
        conversation.messages.push(userMessage);
        renderMessage(userMessage);
        if (messageInput) messageInput.value = "";
        if (inputStatus) inputStatus.textContent = "Message is stored locally for this demo account and is not sent to an AI service.";
        const directSafety = isDirectSafetyExample(text);
        let reply = directSafety ? exampleReplies.safety : text ? responseFor(text, mode) : (attachment.type === "image" ? exampleReplies.image : exampleReplies.pdf);
        const assistantMessage = { text: reply, sender: "assistant", attachment: null };
        conversation.messages.push(assistantMessage);
        renderMessage(assistantMessage);
        persistConversations();
        conversationList && renderConversationList();
        chatMessages.scrollTop = chatMessages.scrollHeight;
    }
    function setSelectedAttachment(file, type) {
        clearSelectedAttachment();
        if (!file) return;
        if (file.size > 10 * 1024 * 1024) {
            if (inputStatus) inputStatus.textContent = "Choose a file smaller than 10 MB.";
            return;
        }
        selectedAttachment = { file: file, type: type };
        if (type === "image") {
            selectedPreviewUrl = URL.createObjectURL(file);
            attachmentPreviewImage.src = selectedPreviewUrl;
            attachmentPreviewName.textContent = file.name || "Selected image";
            attachmentPreview.hidden = false;
            if (inputStatus) inputStatus.textContent = "Image preview is local only; it is not sent or analyzed.";
        } else {
            pdfPreviewName.textContent = file.name;
            pdfPreviewName.dataset.i18nIgnore = "";
            pdfPreviewSize.textContent = formatSize(file.size);
            pdfPreview.hidden = false;
            if (inputStatus) inputStatus.textContent = "PDF is listed locally; its contents are not opened, sent, or analyzed.";
        }
    }
    function clearSelectedAttachment() {
        selectedAttachment = null;
        if (selectedPreviewUrl) URL.revokeObjectURL(selectedPreviewUrl);
        selectedPreviewUrl = null;
        if (attachmentPreviewImage) attachmentPreviewImage.removeAttribute("src");
        if (attachmentPreviewName) attachmentPreviewName.textContent = "";
        if (attachmentPreview) attachmentPreview.hidden = true;
        if (pdfPreviewName) pdfPreviewName.textContent = "";
        if (pdfPreviewSize) pdfPreviewSize.textContent = "";
        if (pdfPreview) pdfPreview.hidden = true;
        if (imageInput) imageInput.value = "";
        if (pdfInput) pdfInput.value = "";
    }
    if (chooseImageButton && imageInput) {
        chooseImageButton.addEventListener("click", function () { imageInput.click(); });
        imageInput.addEventListener("change", function () {
            const file = imageInput.files?.[0];
            if (!file) return;
            if (!file.type.startsWith("image/")) { if (inputStatus) inputStatus.textContent = "Choose a valid image file."; imageInput.value = ""; return; }
            setSelectedAttachment(file, "image");
            imageInput.value = "";
        });
    }
    if (choosePdfButton && pdfInput) {
        choosePdfButton.addEventListener("click", function () { pdfInput.click(); });
        pdfInput.addEventListener("change", function () {
            const file = pdfInput.files?.[0];
            if (!file) return;
            if (file.type !== "application/pdf" && !file.name.toLowerCase().endsWith(".pdf")) { if (inputStatus) inputStatus.textContent = "Choose a valid PDF file."; pdfInput.value = ""; return; }
            setSelectedAttachment(file, "pdf");
            pdfInput.value = "";
        });
    }
    removeAttachmentButton?.addEventListener("click", function () { clearSelectedAttachment(); if (inputStatus) inputStatus.textContent = "Image removed. It was not sent."; });
    removePdfButton?.addEventListener("click", function () { clearSelectedAttachment(); if (inputStatus) inputStatus.textContent = "PDF removed. It was not sent."; });
    chatForm?.addEventListener("submit", function (event) {
        event.preventDefault();
        if (!messageInput) return;
        if (!messageInput.value.trim() && !selectedAttachment) { messageInput.focus(); return; }
        const attachment = selectedAttachment;
        sendMessage(messageInput.value, attachment);
        if (attachment) clearSelectedAttachment();
        messageInput.focus();
    });

    async function openCamera() {
        if (!navigator.mediaDevices?.getUserMedia) { if (inputStatus) inputStatus.textContent = "Camera preview is not supported by this browser."; return; }
        try {
            cameraStream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
            cameraPreview.srcObject = cameraStream;
            cameraPanel.hidden = false;
            if (inputStatus) inputStatus.textContent = "Camera preview is active on this device only.";
        } catch (error) {
            if (inputStatus) inputStatus.textContent = error.name === "NotAllowedError" ? "Camera permission was denied. You can choose an image instead." : "Camera could not be opened. Check device availability or choose an image.";
        }
    }
    function stopCamera() {
        if (cameraStream) cameraStream.getTracks().forEach(function (track) { track.stop(); });
        cameraStream = null;
        if (cameraPreview) cameraPreview.srcObject = null;
        if (cameraPanel) cameraPanel.hidden = true;
        if (inputStatus) inputStatus.textContent = "Camera stopped. No video was saved or sent.";
    }
    takePhotoButton?.addEventListener("click", openCamera);
    stopCameraButton?.addEventListener("click", stopCamera);
    captureCameraButton?.addEventListener("click", function () {
        if (!cameraPreview.videoWidth) { if (inputStatus) inputStatus.textContent = "Camera preview is not ready yet."; return; }
        const canvas = document.createElement("canvas");
        canvas.width = cameraPreview.videoWidth;
        canvas.height = cameraPreview.videoHeight;
        canvas.getContext("2d").drawImage(cameraPreview, 0, 0);
        canvas.toBlob(function (blob) {
            if (blob) setSelectedAttachment(new File([blob], "camera-photo.jpg", { type: "image/jpeg" }), "image");
            stopCamera();
        }, "image/jpeg", 0.9);
    });

    async function startRecording() {
        if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) { if (inputStatus) inputStatus.textContent = "Local voice recording is not supported by this browser."; return; }
        try {
            microphoneStream = await navigator.mediaDevices.getUserMedia({ audio: true });
            mediaRecorder = new MediaRecorder(microphoneStream);
            mediaRecorder.onstop = function () {
                microphoneStream?.getTracks().forEach(function (track) { track.stop(); });
                microphoneStream = null;
                if (voicePanel) voicePanel.hidden = true;
                if (voiceButton) voiceButton.setAttribute("aria-pressed", "false");
                if (inputStatus) inputStatus.textContent = "Recording stopped. Audio was discarded; it was not saved, sent, or analyzed.";
            };
            mediaRecorder.start();
            isRecording = true;
            voicePanel.hidden = false;
            voiceButton.setAttribute("aria-pressed", "true");
            if (inputStatus) inputStatus.textContent = "Recording locally. Audio is not sent or analyzed.";
        } catch (error) {
            microphoneStream?.getTracks().forEach(function (track) { track.stop(); });
            microphoneStream = null;
            if (inputStatus) inputStatus.textContent = error.name === "NotAllowedError" ? "Microphone permission was denied. You can type a message instead." : "Microphone could not be opened. Check device availability or type a message.";
        }
    }
    function stopRecording() {
        if (mediaRecorder && mediaRecorder.state !== "inactive") mediaRecorder.stop();
        isRecording = false;
    }
    voiceButton?.addEventListener("click", function () { if (isRecording) stopRecording(); else startRecording(); });
    stopRecordingButton?.addEventListener("click", stopRecording);

    newChatButton?.addEventListener("click", function () {
        const conversation = makeConversation();
        conversations.push(conversation);
        currentConversationId = conversation.id;
        clearSelectedAttachment();
        if (inputStatus) inputStatus.textContent = "New demo conversation. Messages are stored locally for this demo account.";
        renderCurrentConversation();
        persistConversations();
    });
    document.querySelectorAll("[data-start-mode]").forEach(function (button) {
        button.addEventListener("click", function () {
            const mode = button.dataset.startMode;
            if (!modes[mode]) return;
            const conversation = makeConversation();
            conversation.mode = mode;
            conversations.push(conversation);
            currentConversationId = conversation.id;
            clearSelectedAttachment();
            persistConversations();
            renderCurrentConversation();
            messageInput?.focus();
        });
    });

    function openSidebar() {
        if (!sidebar || !sidebarOverlay || !menuButton) return;
        sidebar.classList.add("open"); sidebarOverlay.classList.add("visible"); menuButton.setAttribute("aria-expanded", "true");
    }
    function closeSidebar() {
        if (!sidebar || !sidebarOverlay || !menuButton) return;
        sidebar.classList.remove("open"); sidebarOverlay.classList.remove("visible"); menuButton.setAttribute("aria-expanded", "false");
    }
    menuButton?.addEventListener("click", function () { sidebar?.classList.contains("open") ? closeSidebar() : openSidebar(); });
    sidebarOverlay?.addEventListener("click", closeSidebar);
    sidebar?.querySelectorAll("a").forEach(function (link) { link.addEventListener("click", closeSidebar); });
    document.addEventListener("keydown", function (event) { if (event.key === "Escape") closeSidebar(); });
    window.addEventListener("resize", function () { if (window.innerWidth > 700) closeSidebar(); });
    logoutButton?.addEventListener("click", function (event) {
        if (window.confirm(translate("Return to the login page?"))) {
            try { sessionStorage.removeItem("nafas.activeDemoAccount.v1"); } catch (error) {}
            window.location.href = "/Account/Logout";
        } else {
            event.preventDefault();
        }
    });
    window.addEventListener("beforeunload", function () {
        conversations.forEach(releaseConversation);
        clearSelectedAttachment();
        if (cameraStream) cameraStream.getTracks().forEach(function (track) { track.stop(); });
        if (mediaRecorder && mediaRecorder.state !== "inactive") mediaRecorder.stop();
        microphoneStream?.getTracks().forEach(function (track) { track.stop(); });
    });
    if (currentYear) currentYear.textContent = new Date().getFullYear();
    if (!conversations.length) conversations.push(makeConversation());
    if (!conversations.some(conversation => conversation.id === currentConversationId)) currentConversationId = conversations[conversations.length - 1].id;
    renderCurrentConversation();
    updateSuggestions();
    renderConversationList();
    window.addEventListener("nafas:languagechange", renderConversationList);
});
