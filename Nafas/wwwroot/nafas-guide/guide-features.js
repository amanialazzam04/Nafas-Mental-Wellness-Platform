"use strict";
(function () {
    const root = document.querySelector("[data-nafas-guide]");
    const tools = root?.querySelector(".ng-extras");
    if (!tools) return;
    const q = s => tools.querySelector(s);
    const all = s => tools.querySelectorAll(s);
    const token = q("[name=__RequestVerificationToken]")?.value;
    const labels = {
        tools:["Guide tools","أدوات الدليل"], tour:["Start guided tour","ابدأ الجولة الإرشادية"],
        replay:["Replay tour","أعد الجولة"], back:["Back","السابق"], next:["Next","التالي"],
        skip:["Skip","تخطي"], finish:["Finish","إنهاء"], aiConsent:["Use local AI for this question only","استخدم الذكاء المحلي لهذا السؤال فقط"],
        cancel:["Cancel processing","إلغاء المعالجة"], mic:["Start microphone","ابدأ الميكروفون"],
        stopMic:["Stop microphone","أوقف الميكروفون"], speak:["Read last answer","اقرأ آخر رد"],
        stopSpeech:["Stop audio","أوقف الصوت"], file:["Private document (PDF, DOCX, TXT; up to 2 MB and 3300 characters)","مستند خاص (PDF أو DOCX أو TXT، حتى 2 ميغابايت و3300 حرف)"],
        docConsent:["Process this document locally once","أوافق على معالجة هذا المستند محليًا مرة واحدة"],
        explain:["Explain document","اشرح المستند"], remove:["Remove document","إزالة المستند"],
        unavailable:["Local processing is unavailable. Try again later.","المعالجة المحلية غير متاحة. حاول لاحقًا."],
        fallback:["I do not have verified information on that. Try a suggested question or Help & Support.","لا تتوفر لدي معلومات موثقة عن ذلك. جرّب سؤالًا مقترحًا أو المساعدة والدعم."],
        voice:["Voice is available only when the browser confirms local processing.","يتاح الصوت عندما يؤكد المتصفح المعالجة المحلية فقط."],
        tourIntro:["Explore your available pages at your own pace.","استكشف صفحاتك المتاحة بالسرعة التي تناسبك."],
        fileError:["Check the file type, size and text length.","تحقق من نوع الملف وحجمه وطول النص."],
        done:["Tour complete.","اكتملت الجولة."]
    };
    let lang = "en", resources = null, active = null, step = -1, visited = false;
    let recognition = null, localRecognition = false, micActive = false;
    const tr = key => labels[key]?.[lang === "ar" ? 1 : 0] || "";
    const status = text => { q("[data-tool-status]").textContent = text; };
    const key = () => "nafas.guide.tour.v1:" + (resources?.accountScope || "guest");
    function remember(value) { try { sessionStorage.setItem(key(), value); } catch (_) {} }
    function saved() { try { return sessionStorage.getItem(key()); } catch (_) { return null; } }
    function tourRender() {
        const box = q(".ng-tour"), links = resources?.links || [];
        box.hidden = step < 0 || !links.length;
        if (box.hidden) return;
        const link = links[step];
        q("[data-tour-text]").textContent = (step + 1) + " / " + links.length + " · " + (lang === "ar" ? link.ar : link.en);
        const anchor = q("[data-tour-link]");
        anchor.href = link.path;
        anchor.textContent = lang === "ar" ? link.ar : link.en;
        q("[data-tour-back]").disabled = step === 0;
        q("[data-tour-next]").textContent = tr(step === links.length - 1 ? "finish" : "next");
    }
    function finishTour() { step = -1; remember("done"); q("[data-tour-offer]").hidden = true; tourRender(); status(tr("done")); }
    function stop() {
        active?.abort(); active = null;
        q("[data-cancel]").hidden = true;
        window.speechSynthesis?.cancel();
        if (recognition && micActive) recognition.abort();
        micActive = false;
        if (q("[data-stop-speech]")) q("[data-stop-speech]").hidden = true;
    }
    function setLanguage(value) {
        lang = value === "ar" ? "ar" : "en";
        all("[data-extra-label]").forEach(el => { el.textContent = tr(el.dataset.extraLabel); });
        q("[data-voice-status]").textContent = tr("voice");
        if (micActive) recognition?.abort();
        window.speechSynthesis?.cancel();
        tourRender();
        if (resources) renderLinks();
        updateVoice();
    }
    function renderLinks() {
        const box = q(".ng-tool-links"); box.replaceChildren();
        (resources?.links || []).forEach(link => {
            const a = document.createElement("a"); a.href = link.path;
            a.textContent = lang === "ar" ? link.ar : link.en; box.append(a);
        });
    }
    async function post(url, data, controller) {
        data.append("__RequestVerificationToken", token || "");
        const response = await fetch(url, {method:"POST", body:data, credentials:"same-origin",
            cache:"no-store", signal:controller.signal});
        if (!response.ok || !response.headers.get("content-type")?.includes("application/json")) throw new Error("Unavailable");
        return await response.json();
    }
    function begin() {
        stop(); active = new AbortController(); q("[data-cancel]").hidden = false; return active;
    }
    function end(controller) {
        if (active === controller) { active = null; q("[data-cancel]").hidden = true; }
    }
    function handle(question, language, topic, addMessage) {
        const consent = q("[data-ai-consent]").checked && !!resources?.localAi;
        if (topic?.priority || (topic && topic.id !== "public-plans" && !consent) || !resources || !token) return false;
        q("[data-ai-consent]").checked = false;
        addMessage("user", question, language);
        const controller = begin();
        const data = new FormData(); data.append("question", question);
        data.append("language", language); data.append("consent", String(consent));
        post(tools.dataset.ask, data, controller).then(result => {
            if (controller.signal.aborted) return;
            const item = addMessage("answer", result.text || (language === "ar"
                ? labels[result.kind === "unavailable" ? "unavailable" : "fallback"][1]
                : labels[result.kind === "unavailable" ? "unavailable" : "fallback"][0]), language);
            item.dataset.ngDynamic = "";
        }).catch(() => {
            if (!controller.signal.aborted) {
                const item = addMessage("answer", language === "ar" ? labels.unavailable[1] : labels.unavailable[0], language);
                item.dataset.ngDynamic = "";
            }
        }).finally(() => end(controller));
        return true;
    }
    async function updateVoice() {
        const synth = window.speechSynthesis;
        const localVoice = synth?.getVoices().some(v => v.localService && v.lang.toLowerCase().startsWith(lang));
        q("[data-speak]").hidden = !localVoice;
        const SR = window.SpeechRecognition || window.webkitSpeechRecognition;
        localRecognition = false; q("[data-mic]").hidden = true;
        if (SR && "processLocally" in SR.prototype && typeof SR.available === "function") {
            try {
                const available = await SR.available({langs:[lang === "ar" ? "ar" : "en-US"], processLocally:true});
                localRecognition = available === "available";
                q("[data-mic]").hidden = !localRecognition;
            } catch (_) {}
        }
    }
    q("[data-mic]").addEventListener("click", () => {
        if (micActive) { recognition?.stop(); return; }
        if (!localRecognition) return;
        const SR = window.SpeechRecognition || window.webkitSpeechRecognition;
        recognition = new SR(); recognition.processLocally = true;
        recognition.lang = lang === "ar" ? "ar" : "en-US";
        recognition.interimResults = false;
        recognition.onresult = event => {
            const input = root.querySelector("#ng-input");
            input.value = (input.value + " " + event.results[0][0].transcript).trim().slice(0,500);
            input.dispatchEvent(new Event("input", {bubbles:true}));
        };
        recognition.onend = recognition.onerror = () => {
            micActive = false; q("[data-mic]").textContent = tr("mic");
        };
        try { recognition.start(); micActive = true; q("[data-mic]").textContent = tr("stopMic"); }
        catch (_) { micActive = false; status(tr("unavailable")); }
    });
    q("[data-speak]").addEventListener("click", () => {
        const synth = window.speechSynthesis;
        const voice = synth?.getVoices().find(v => v.localService && v.lang.toLowerCase().startsWith(lang));
        const messages = root.querySelectorAll(".ng-answer p");
        if (!voice || !messages.length) return;
        synth.cancel();
        const utterance = new SpeechSynthesisUtterance(messages[messages.length - 1].textContent);
        utterance.voice = voice; utterance.lang = voice.lang;
        utterance.onend = utterance.onerror = () => { q("[data-stop-speech]").hidden = true; };
        q("[data-stop-speech]").hidden = false; synth.speak(utterance);
    });
    q("[data-stop-speech]").addEventListener("click", () => {
        window.speechSynthesis?.cancel(); q("[data-stop-speech]").hidden = true;
    });
    q("[data-tour-start]").addEventListener("click", () => {
        if (!resources?.links.length) return;
        step = 0; visited = true; remember("started:0"); q("[data-tour-offer]").hidden = true; tourRender();
    });
    q("[data-tour-back]").addEventListener("click", () => { if (step > 0) step--; remember("started:" + step); tourRender(); });
    q("[data-tour-next]").addEventListener("click", () => {
        if (step >= resources.links.length - 1) finishTour(); else { step++; remember("started:" + step); tourRender(); }
    });
    q("[data-tour-skip]").addEventListener("click", finishTour);
    q("[data-cancel]").addEventListener("click", () => { stop(); status(tr("unavailable")); });
    const doc = q(".ng-document"), file = doc.querySelector("[type=file]"), check = q("[data-doc-consent]");
    const result = q("[data-doc-result]");
    function remove() { stop(); doc.reset(); result.textContent = ""; }
    q("[data-remove]").addEventListener("click", remove);
    doc.addEventListener("submit", event => {
        event.preventDefault();
        const f = file.files[0];
        if (!check.checked || !f || f.size > 2000000 || !/\.(pdf|docx|txt)$/i.test(f.name)) {
            result.textContent = tr("fileError"); return;
        }
        const controller = begin(), data = new FormData();
        data.append("file", f); data.append("language", lang); data.append("consent", "true");
        check.checked = false; result.textContent = "";
        post(tools.dataset.document, data, controller).then(r => {
            if (!controller.signal.aborted) result.textContent = r.text || tr("unavailable");
        }).catch(() => { if (!controller.signal.aborted) result.textContent = tr("fileError"); })
          .finally(() => { file.value = ""; end(controller); });
    });
    window.addEventListener("nafas:guide-close", () => {
        remove(); q("[data-ai-consent]").checked = false; status("");
    });
    window.speechSynthesis?.addEventListener("voiceschanged", updateVoice);
    window.NafasGuideFeatures = {setLanguage, handle};
    fetch(tools.dataset.resources, {credentials:"same-origin", cache:"no-store"}).then(r => {
        if (!r.ok) throw new Error(); return r.json();
    }).then(r => {
        resources = r;
        q("[data-ai-option]").hidden = !r.localAi; doc.hidden = !r.documents;
        renderLinks();
        if (!saved()) q("[data-tour-offer]").hidden = false;
        else if (saved().startsWith("started:")) {
            step = Math.min(Math.max(0, Number(saved().split(":")[1]) || 0), Math.max(0, r.links.length - 1));
            tourRender();
        }
        if (saved() === "done") q("[data-tour-start]").textContent = tr("replay");
    }).catch(() => { status(tr("unavailable")); });
}());
