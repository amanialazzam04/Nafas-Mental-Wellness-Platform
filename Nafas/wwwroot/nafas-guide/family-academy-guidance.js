"use strict";
window.NafasAcademyGuideTopics = [
  {id:"academy-start",question:["How do I start learning?","كيف أبدأ التعلّم؟"],match:["start learning","ابدأ التعلم"],answer:["Choose Start Learning or open a learning path. Select a lesson to read it.","اختر ابدأ التعلّم أو افتح مسارًا تعليميًا ثم اختر درسًا لقراءته."],links:["familyAcademy"]},
  {id:"academy-complete",question:["How do I complete a lesson?","كيف أكمل درسًا؟"],match:["complete a lesson","أكمل درس"],answer:["In the lesson, choose Mark as Completed or answer the knowledge check correctly. Your progress is saved in this browser for your account.","داخل الدرس اختر تحديد كمكتمل أو أجب عن سؤال المعرفة إجابة صحيحة. يُحفظ تقدمك لحسابك في هذا المتصفح."],links:["familyAcademy"]},
  {id:"academy-saved",question:["Where are saved lessons?","أين الدروس المحفوظة؟"],match:["saved lessons","الدروس المحفوظة"],answer:["Use Bookmark Lesson in the reading view. Saved lessons appear on the Academy overview.","استخدم حفظ الدرس في صفحة القراءة. تظهر الدروس المحفوظة في الصفحة الرئيسية للأكاديمية."],links:["familyAcademy"]},
  {id:"academy-progress",question:["How is learning progress calculated?","كيف يُحسب تقدم التعلّم؟"],match:["learning progress","تقدم التعلم"],answer:["Progress counts each unique completed lesson once, even when it belongs to more than one path.","يُحسب كل درس مكتمل مرة واحدة، حتى إن كان ضمن أكثر من مسار."],links:["familyAcademy"]}
];
window.NafasAcademyGuideTopics.forEach(topic=>topic.match.push(...topic.question));
