"use strict";
// Static platform guidance. No account or linked-person data is read.
window.NafasFamilyPortalTopics = (() => {
  const topic = (id, question, answer, links) => ({id, question, match:question.slice(), answer, links});
  const loved = topic("family-invite",["How do I invite someone?","كيف أدعو شخصًا؟"],
    ["Use the email invitation form in My Loved Ones. Acceptance and sharing permissions are separate.","استخدم نموذج الدعوة بالبريد في أحبائي. قبول الدعوة وأذونات المشاركة خطوتان منفصلتان."],["familyConnections"]);
  const permissions = topic("family-privacy",["Why can't I see wellness information?","لماذا لا أرى معلومات العافية؟"],
    ["Only information explicitly shared under current permissions and eligibility may appear. Missing data says nothing about wellbeing.","تظهر فقط المعلومات المشتركة صراحةً وفق الأذونات والأهلية الحالية. غياب البيانات لا يدل على حالة العافية."],["familyConnections","familyProfile"]);
  const learning = topic("family-continue",["How do I continue learning?","كيف أتابع التعلّم؟"],
    ["Open Learning & Practice to continue a lesson or review saved lessons. Progress is stored in this browser for this account.","افتح التعلّم والتدريب لمتابعة درس أو مراجعة الدروس المحفوظة. يُحفظ التقدّم لهذا الحساب في هذا المتصفح."],["familyLearning","familyAcademy"]);
  const practice = topic("family-repeat",["Can I repeat a practice scenario?","هل يمكنني إعادة سيناريو التدريب؟"],
    ["Open Practice Conversations and choose any scenario to practise again. These are predefined educational exercises.","افتح تدريب المحادثات واختر أي سيناريو لإعادته. هذه تمارين تعليمية معدّة مسبقًا."],["familyPractice"]);
  const consult = topic("family-request",["How do I request a consultation?","كيف أطلب استشارة؟"],
    ["Explore eligible therapists and complete the request form. A preferred time does not confirm an appointment.","استكشف المختصين المؤهلين وأكمل نموذج الطلب. الوقت المفضل لا يؤكد الموعد."],["familySessions"]);
  const consent = topic("family-beneficiary",["Why is beneficiary approval required?","لماذا تلزم موافقة المستفيد؟"],
    ["A request for another person follows their existing consent requirements. You cannot approve it on their behalf.","يخضع طلب الاستشارة لشخص آخر لمتطلبات موافقته الحالية. لا يمكنك الموافقة نيابة عنه."],["familySessions","familyConnections"]);
  const care = topic("family-self-care",["How can I care for myself while supporting someone?","كيف أعتني بنفسي وأنا أدعم شخصًا؟"],
    ["Explore optional rest, boundaries and breathing suggestions in Caregiver Wellbeing. Stop whenever you wish.","استكشف اقتراحات الراحة والحدود والتنفس الاختيارية في العناية بمقدم الدعم. يمكنك التوقف متى شئت."],["familyCaregiver"]);
  const temporary = topic("family-checkin",["Is my emotional check-in saved?","هل يُحفظ اختياري للمشاعر؟"],
    ["The caregiver check-in stays only on the current page. It is not saved, shared, or sent to AI.","يبقى التأمل في المشاعر في الصفحة الحالية فقط. لا يُحفظ ولا يُشارك ولا يُرسل للذكاء الاصطناعي."],["familyCaregiver"]);
  const safety = topic("family-urgent",["Where can I find urgent support?","أين أجد الدعم العاجل؟"],
    ["Open Safety & Crisis Guidance. For immediate danger contact local emergency services or the nearest emergency department. Nafas cannot contact them for you.","افتح إرشادات السلامة والأزمات. عند الخطر الفوري اتصل بالطوارئ المحلية أو توجّه لأقرب قسم طوارئ. لا يستطيع نفَس الاتصال نيابة عنك."],["familySafety"]);
  const account = topic("family-account",["How do I manage my subscription?","كيف أدير اشتراكي؟"],
    ["Open the account menu and select My Subscription to review the current status and available options.","افتح قائمة الحساب واختر اشتراكي لمراجعة الحالة والخيارات المتاحة."],["familyProfile"]);
  return {
    "family-learning-hub":[learning,practice], "family-loved":[loved,permissions],
    "family-shared":[permissions,loved], "family-consultations":[consult,consent],
    "family-caregiver":[care,temporary], "family-safety":[safety,permissions],
    "family-profile":[account,permissions], "family-help":[account,loved,safety]
  };
})();
