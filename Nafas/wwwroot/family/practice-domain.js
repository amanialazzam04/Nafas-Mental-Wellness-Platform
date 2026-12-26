"use strict";
(() => {
  const categories = [
    { id: "depression", en: "Supporting low mood", ar: "دعم من يمرّ بضيق" },
    { id: "anxiety", en: "Supporting anxiety", ar: "دعم من يشعر بالقلق" },
    { id: "social-withdrawal", en: "Social withdrawal", ar: "الانسحاب الاجتماعي" },
    { id: "professional-help", en: "Encouraging professional help", ar: "التشجيع على طلب مساعدة مختصة" },
    { id: "refuses-help", en: "When help is refused", ar: "عندما يرفض الشخص المساعدة" },
    { id: "boundaries", en: "Boundaries and privacy", ar: "الحدود والخصوصية" },
    { id: "urgent-situations", en: "Urgent safety concerns", ar: "مخاوف السلامة العاجلة" }
  ];
  function recordPractice(history, category, method, timestamp) {
    const rows = Array.isArray(history) ? history.map(row => ({ ...row, methods: [...(row.methods || [])] })) : [];
    let row = rows.find(item => item.category === category);
    if (!row) { row = { category, visits: 0, methods: [], lastPracticedAt: "" }; rows.push(row); }
    row.visits += 1;
    if (!row.methods.includes(method)) row.methods.push(method);
    row.lastPracticedAt = timestamp || new Date().toISOString();
    return rows;
  }
  function freeFeedback(input, language) {
    if (!String(input || "").trim()) return { error: "required", simulated: true, message: "" };
    const ar = language === "ar";
    return { simulated: true, message: ar
      ? "تدرّب تعليمي تجريبي: حاول الإصغاء دون حكم، واسأل الشخص عن نوع الدعم الذي يفضّله. لا يُحلّل هذا التمرين النص ولا يقدّم تقييماً سريرياً."
      : "Simulated learning exercise: try listening without judgment and ask what kind of support the person prefers. This exercise does not analyze your text or provide a clinical assessment." };
  }
  function recordPracticeSession(sessions, entry, timestamp) {
    if (!entry || typeof entry.id !== "string" || !entry.id || !categories.some(item => item.id === entry.category) || !["guided", "free"].includes(entry.method)) return Array.isArray(sessions) ? sessions.slice() : [];
    const rows = Array.isArray(sessions) ? sessions.filter(row => row && typeof row.id === "string" && categories.some(item => item.id === row.category) && ["guided", "free"].includes(row.method)) : [];
    const response = String(entry.response || "").slice(0, 800);
    const next = { id: entry.id.slice(0, 100), category: entry.category, scenarioIndex: Number.isInteger(entry.scenarioIndex) && entry.scenarioIndex >= 0 ? entry.scenarioIndex : null, method: entry.method, response, feedback: String(entry.feedback || "").slice(0, 1000), createdAt: timestamp || new Date().toISOString() };
    return [...rows.filter(row => row.id !== next.id), next].slice(-100);
  }
  window.NafasPracticeDomain = { categories, recordPractice, recordPracticeSession, freeFeedback };
})();
