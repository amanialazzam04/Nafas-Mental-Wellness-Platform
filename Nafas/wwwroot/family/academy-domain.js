"use strict";
(function () {
  const lessonIds = ["wellbeing-basics", "stress-awareness", "active-listening", "supportive-communication", "boundaries-privacy", "caregiver-wellbeing", "depression-basics", "anxiety-basics", "crisis-awareness"];
  const paths = [
    { id: "depression", title: { en: "Understanding Depression", ar: "فهم الاكتئاب" }, description: { en: "Learn general information about depression and supportive ways to check in without diagnosing.", ar: "تعرّف على معلومات عامة حول الاكتئاب وطرق الاطمئنان الداعمة دون تشخيص." }, objectives: { en: ["Describe depression as more than a difficult day", "Listen without labeling", "Encourage qualified support"], ar: ["فهم أن الاكتئاب يتجاوز يومًا صعبًا", "الاستماع دون إطلاق تسميات", "التشجيع على طلب دعم مختص"] }, lessonIds: ["wellbeing-basics", "depression-basics"] },
    { id: "anxiety", title: { en: "Understanding Anxiety", ar: "فهم القلق" }, description: { en: "Understand common experiences of anxiety and offer calm, practical support.", ar: "افهم تجارب القلق الشائعة وقدّم دعمًا هادئًا وعمليًا." }, objectives: { en: ["Notice experiences without diagnosing", "Ask what feels helpful", "Support small manageable steps"], ar: ["ملاحظة التجارب دون تشخيص", "السؤال عن الدعم المفيد", "دعم الخطوات الصغيرة الممكنة"] }, lessonIds: ["stress-awareness", "anxiety-basics"] },
    { id: "communication", title: { en: "Communication & Active Listening", ar: "التواصل والاستماع الفعّال" }, description: { en: "Practise listening, open questions, and respectful communication.", ar: "تدرّب على الاستماع والأسئلة المفتوحة والتواصل باحترام." }, objectives: { en: ["Use open questions", "Reflect what you heard", "Respect privacy and boundaries"], ar: ["استخدام الأسئلة المفتوحة", "إعادة صياغة ما سمعته", "احترام الخصوصية والحدود"] }, lessonIds: ["active-listening", "supportive-communication", "boundaries-privacy"] },
    { id: "emotional-support", title: { en: "Providing Emotional Support", ar: "تقديم الدعم العاطفي" }, description: { en: "Respond with empathy and offer practical help with permission.", ar: "استجب بتعاطف واعرض مساعدة عملية بعد الاستئذان." }, objectives: { en: ["Acknowledge feelings", "Offer choices", "Encourage professional help when wanted"], ar: ["تفهم المشاعر", "تقديم الخيارات", "التشجيع على الدعم المهني عند الرغبة"] }, lessonIds: ["supportive-communication", "depression-basics"] },
    { id: "self-care", title: { en: "Self-Care for Supporters", ar: "العناية الذاتية لمقدّمي الدعم" }, description: { en: "Build sustainable boundaries and care for your own wellbeing.", ar: "ضع حدودًا مستدامة واعتنِ بعافيتك." }, objectives: { en: ["Recognize your limits", "Make room for rest", "Seek support for yourself"], ar: ["التعرّف على حدودك", "إتاحة مساحة للراحة", "طلب الدعم لنفسك"] }, lessonIds: ["caregiver-wellbeing"] },
    { id: "crisis-awareness", title: { en: "Crisis Awareness", ar: "الوعي بالأزمات" }, description: { en: "Learn general steps for urgent situations and when to contact local emergency help.", ar: "تعلّم خطوات عامة للمواقف العاجلة ومتى تطلب المساعدة الطارئة المحلية." }, objectives: { en: ["Take statements about immediate safety seriously", "Do not promise secrecy", "Use verified local emergency resources"], ar: ["أخذ التصريحات المتعلقة بالسلامة الفورية بجدية", "عدم الوعد بالسرية", "استخدام موارد الطوارئ المحلية الموثوقة"] }, lessonIds: ["crisis-awareness", "boundaries-privacy"] }
  ];
  function toggleBookmark(bookmarks, id) {
    if (!lessonIds.includes(id)) return Array.isArray(bookmarks) ? bookmarks.slice() : [];
    const current = Array.isArray(bookmarks) ? bookmarks.filter(value => lessonIds.includes(value)) : [];
    return current.includes(id) ? current.filter(value => value !== id) : [...current, id];
  }
  function recordHistory(history, id, timestamp) {
    if (!lessonIds.includes(id)) return Array.isArray(history) ? history.slice() : [];
    const list = Array.isArray(history) ? history.filter(item => item && lessonIds.includes(item.lessonId)) : [];
    const previous = list.find(item => item.lessonId === id);
    const next = { lessonId: id, firstViewedAt: previous?.firstViewedAt || timestamp, lastViewedAt: timestamp, views: (Number(previous?.views) || 0) + 1 };
    return [...list.filter(item => item.lessonId !== id), next].slice(-100);
  }
  function continueLesson(ids, completed, lastLessonId, indexForId) {
    const order = Array.isArray(ids) ? ids.filter(id => lessonIds.includes(id)) : [];
    const done = new Set(Array.isArray(completed) ? completed : []);
    const lastIndex = order.indexOf(lastLessonId);
    if (lastIndex >= 0 && !done.has(indexForId(lastLessonId))) return lastLessonId;
    return order.find(id => !done.has(indexForId(id))) || null;
  }
  function pathProgress(path, completed) {
    const done = new Set(Array.isArray(completed) ? completed : []);
    const ids = Array.isArray(path?.lessonIds) ? path.lessonIds : [];
    const count = ids.filter(id => done.has(lessonIds.indexOf(id))).length;
    return { completed: count, total: ids.length, percentage: ids.length ? Math.round(count / ids.length * 100) : 0 };
  }
  function achievements(completed, total) {
    const values = new Set(Array.isArray(completed) ? completed : []), count = values.size, safeTotal = Math.max(1, Number(total) || lessonIds.length);
    const result = [];
    if (count > 0) result.push({ id: "first-lesson", title: { en: "First Step", ar: "الخطوة الأولى" } });
    if (count >= Math.ceil(safeTotal / 2)) result.push({ id: "halfway", title: { en: "Learning Halfway", ar: "منتصف التعلّم" } });
    if (count >= safeTotal) result.push({ id: "course-complete", title: { en: "Learning Path Completed", ar: "اكتمل مسار التعلّم" } });
    return result;
  }
  window.NafasAcademyDomain = { lessonIds, paths, toggleBookmark, recordHistory, continueLesson, pathProgress, achievements };
})();
