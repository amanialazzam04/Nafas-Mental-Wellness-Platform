"use strict";
(() => {
  const text = {
    en: {
      familySpace: "Family Space", academyShort: "Mental Health Academy", portal: "Family Portal", menuLabel: "Toggle Family Portal navigation",
      eyebrow: "LEARN AT YOUR OWN PACE", title: "Mental Health Academy",
      description: "Educational lessons and learning progress for family supporters.",
      languageLabel: "Language", progressEyebrow: "YOUR LEARNING", progressTitle: "Learning progress",
      progressLabel: "Learning progress", progressNote: "Sample educational content for this demo; qualified mental health review is required before production publication.",
      topicsEyebrow: "LEARNING PATHS", topicsTitle: "Six learning paths", lessonNavigation: "Academy lessons",
      selectLesson: "Choose a lesson to begin", selectLessonHelp: "Select any topic from the learning path.",
      lesson: "LESSON", minutes: "min", keyTakeaway: "Key takeaway", video: "Video lesson preview",
      videoDemo: "Illustrative demo only · no video is playing", quiz: "Quick knowledge check",
      correct: "Correct. This lesson is now marked complete.", incorrect: "Not quite. Review the lesson and try again.",
      completed: "Completed", notCompleted: "Not completed", saveError: "Progress could not be saved in this browser.",
      continueLearning: "Continue Learning", previous: "Previous Lesson", next: "Next Lesson", markCompleted: "Mark as Completed", bookmarked: "Bookmarked", bookmark: "Bookmark Lesson", removeBookmark: "Remove Bookmark", historyTitle: "Learning History", achievementsTitle: "Learning Achievements", noHistory: "Your lesson history will appear here.", noAchievements: "Complete lessons to earn learning achievements.", pathProgress: "{done} of {total} lessons complete", courseComplete: "All learning paths completed", sampleReview: "Sample education content · Qualified professional review is required before publication.", explanation: "Explanation",
      disclaimer: "Educational demonstration only. These lessons are general information, not diagnosis, therapy, or emergency support.",
      documentTitle: "Mental Health Academy | Nafas"
    },
    ar: {
      familySpace: "مساحة العائلة", academyShort: "أكاديمية الصحة النفسية", portal: "بوابة العائلة", menuLabel: "فتح أو إغلاق قائمة بوابة العائلة",
      eyebrow: "تعلّم حسب وتيرتك", title: "أكاديمية الصحة النفسية",
      description: "دروس توعوية ومسار تعلّم لأفراد الأسرة الداعمين.",
      languageLabel: "اللغة", progressEyebrow: "تعلّمك", progressTitle: "تقدّم التعلّم",
      progressLabel: "تقدّم التعلّم", progressNote: "محتوى تثقيفي نموذجي لهذا العرض؛ يلزم مراجعته من مختص صحة نفسية مؤهل قبل نشره.",
      topicsEyebrow: "مسارات التعلّم", topicsTitle: "ستة مسارات تعليمية", lessonNavigation: "دروس الأكاديمية",
      selectLesson: "اختر درسًا للبدء", selectLessonHelp: "اختر موضوعًا من مسار التعلّم.",
      lesson: "الدرس", minutes: "دقائق", keyTakeaway: "الخلاصة", video: "معاينة درس فيديو",
      videoDemo: "عرض توضيحي فقط · لا يتم تشغيل فيديو", quiz: "اختبر معرفتك",
      correct: "إجابة صحيحة. تم تسجيل إكمال هذا الدرس.", incorrect: "ليست الإجابة الصحيحة. راجع الدرس وحاول مرة أخرى.",
      completed: "مكتمل", notCompleted: "غير مكتمل", saveError: "تعذّر حفظ التقدّم في هذا المتصفح.",
      continueLearning: "متابعة التعلّم", previous: "الدرس السابق", next: "الدرس التالي", markCompleted: "تحديد كمكتمل", bookmarked: "محفوظ في المفضلة", bookmark: "حفظ الدرس", removeBookmark: "إزالة من المفضلة", historyTitle: "سجل التعلّم", achievementsTitle: "إنجازات التعلّم", noHistory: "سيظهر سجل دروسك هنا.", noAchievements: "أكمل الدروس لتحصل على إنجازات تعليمية.", pathProgress: "اكتمل {done} من {total} دروس", courseComplete: "اكتملت جميع مسارات التعلّم", sampleReview: "محتوى تثقيفي نموذجي · يلزم مراجعته من مختص مؤهل قبل النشر.", explanation: "التوضيح",
      disclaimer: "محتوى توعوي تجريبي فقط. هذه الدروس معلومات عامة وليست تشخيصًا أو علاجًا أو دعمًا للطوارئ.",
      documentTitle: "أكاديمية الصحة النفسية | نفَس"
    }
  };

  const lessons = [
    {
      en: { title: "Understanding mental wellbeing", topic: "Wellbeing basics", minutes: 4,
        paragraphs: ["Mental wellbeing includes how we feel, think, relate to others, and manage everyday demands. It can change over time and is shaped by many personal and social factors.", "A difficult day or a change in mood does not by itself tell you whether someone has a mental health condition. Ask what they are experiencing and what kind of support they would welcome."],
        takeaway: "Be curious about the person's experience. Avoid diagnosing or making assumptions.",
        question: "Which statement about mental wellbeing is most accurate?", choices: ["It can change and is influenced by many factors.", "One difficult day confirms a mental health condition.", "It looks exactly the same for everyone."], answer: 0 },
      ar: { title: "فهم العافية النفسية", topic: "أساسيات العافية", minutes: 4,
        paragraphs: ["تشمل العافية النفسية مشاعرنا وأفكارنا وعلاقاتنا بالآخرين وطريقة تعاملنا مع متطلبات الحياة اليومية. وقد تتغير مع الوقت وتتأثر بعوامل شخصية واجتماعية متعددة.", "لا يكفي يوم صعب أو تغيّر في المزاج وحده لمعرفة ما إذا كان لدى الشخص اضطراب نفسي. اسأله عمّا يمرّ به ونوع الدعم الذي يفضّله."],
        takeaway: "استمع إلى تجربة الشخص بفضول واحترام، وتجنّب التشخيص أو الافتراضات.",
        question: "أي عبارة تصف العافية النفسية بدقة أكبر؟", choices: ["قد تتغير وتتأثر بعوامل متعددة.", "اليوم الصعب يؤكد وجود اضطراب نفسي.", "تبدو بالطريقة نفسها لدى الجميع."], answer: 0 }
    },
    {
      en: { title: "Recognizing stress and overwhelm", topic: "Stress awareness", minutes: 5,
        paragraphs: ["Stress is a response to demands or uncertainty. People may notice changes in sleep, concentration, energy, patience, or body tension, but signs differ from person to person.", "Rather than deciding what a sign means, check in gently. A small practical offer or a calm conversation may help; ongoing or intense distress can call for qualified professional support."],
        takeaway: "Notice changes with care, ask openly, and encourage professional support when needed.",
        question: "What is a considerate way to respond when someone seems overwhelmed?", choices: ["Ask how they are and what support would help.", "Tell them exactly what condition they have.", "Assume they want advice immediately."], answer: 0 },
      ar: { title: "التعرّف على الضغط والإرهاق", topic: "الوعي بالضغط", minutes: 5,
        paragraphs: ["الضغط استجابة لمتطلبات أو مواقف غير مؤكدة. قد يلاحظ الشخص تغيّرات في النوم أو التركيز أو الطاقة أو الصبر أو توتّر الجسم، لكن العلامات تختلف من شخص لآخر.", "بدلًا من تفسير العلامة نيابة عنه، اسأله بلطف. قد تساعده مساعدة عملية بسيطة أو محادثة هادئة، وقد يحتاج الضيق المستمر أو الشديد إلى دعم مختص مؤهل."],
        takeaway: "لاحظ التغيّرات باهتمام، واسأل بلطف، وشجّع على الاستعانة بمختص عند الحاجة.",
        question: "ما الطريقة المراعية للتعامل مع شخص يبدو مرهقًا؟", choices: ["اسأله عن حاله وعن الدعم الذي قد يفيده.", "أخبره بالتشخيص الذي تعتقد أنه لديه.", "افترض أنه يريد نصيحة فورية."], answer: 0 }
    },
    {
      en: { title: "Listening without judgment", topic: "Active listening", minutes: 4,
        paragraphs: ["Listening can help someone feel heard. Give them time, use open questions, and reflect what you understood without rushing to compare experiences or solve the problem.", "You can ask whether they would prefer you to listen, think through options together, or help with a practical task. Respecting their choice is part of supportive listening."],
        takeaway: "Listen first. Ask what kind of response they want before offering solutions.",
        question: "What is a helpful first response when someone shares something difficult?", choices: ["Thank them for telling you and ask if they want to say more.", "Compare their experience to someone else's.", "Immediately explain how they should fix it."], answer: 0 },
      ar: { title: "الاستماع دون إصدار أحكام", topic: "الاستماع الفعّال", minutes: 4,
        paragraphs: ["قد يساعد الاستماع الشخص على الشعور بأن صوته مسموع. امنحه الوقت، واستخدم أسئلة مفتوحة، وأعد صياغة ما فهمته دون مقارنة تجربته بتجارب الآخرين أو التسرّع في حل المشكلة.", "يمكنك سؤاله إن كان يفضّل أن تستمع إليه، أو أن تفكّرا معًا في الخيارات، أو أن تساعده في أمر عملي. احترام اختياره جزء من الاستماع الداعم."],
        takeaway: "استمع أولًا، واسأل عن نوع الاستجابة التي يفضّلها قبل اقتراح الحلول.",
        question: "ما الاستجابة الأولى المفيدة عندما يشاركك شخص أمرًا صعبًا؟", choices: ["اشكره على مشاركته واسأله إن كان يرغب في إخبارك بالمزيد.", "قارن تجربته بتجربة شخص آخر.", "اشرح له فورًا كيف يجب أن يحل المشكلة."], answer: 0 }
    },
    {
      en: { title: "Communicating supportively", topic: "Supportive communication", minutes: 5,
        paragraphs: ["Supportive words acknowledge feelings without minimizing them. Phrases such as “That sounds difficult” or “Thank you for telling me” can open a conversation.", "Try to avoid blame, pressure, or promises you cannot keep. Ask simple questions and allow the other person to choose what they want to share."],
        takeaway: "Acknowledge the feeling and keep your language calm, respectful, and open.",
        question: "Which phrase best acknowledges someone's feelings?", choices: ["That sounds difficult; would you like to tell me more?", "Other people have it worse.", "You should stop feeling that way."], answer: 0 },
      ar: { title: "التواصل بطريقة داعمة", topic: "التواصل الداعم", minutes: 5,
        paragraphs: ["تعترف الكلمات الداعمة بالمشاعر دون التقليل منها. عبارات مثل «يبدو أن الأمر صعب» أو «شكرًا لأنك أخبرتني» قد تفتح باب الحديث.", "حاول تجنّب اللوم والضغط والوعود التي لا تستطيع الوفاء بها. اطرح أسئلة بسيطة واترك للشخص اختيار ما يريد مشاركته."],
        takeaway: "اعترف بالمشاعر واستخدم لغة هادئة ومحترمة ومنفتحة.",
        question: "أي عبارة تعبّر بشكل أفضل عن تفهّم مشاعر شخص ما؟", choices: ["يبدو أن الأمر صعب، هل ترغب في إخباري بالمزيد؟", "هناك من يعاني أكثر منك.", "يجب أن تتوقف عن الشعور بهذه الطريقة."], answer: 0 }
    },
    {
      en: { title: "Respecting boundaries and privacy", topic: "Boundaries & privacy", minutes: 5,
        paragraphs: ["A supportive relationship still needs consent and privacy. Ask before sharing someone's personal information or involving another person, except where immediate safety requires urgent local help.", "Offer choices and accept “no” where possible. A person's journal, private conversations, and health details are theirs to share or keep private."],
        takeaway: "Ask permission, share only what is agreed, and respect personal limits.",
        question: "Before sharing someone's personal story with another person, what should you do?", choices: ["Ask for their permission and explain what you plan to share.", "Share it if you think it might help.", "Post it without identifying details."], answer: 0 },
      ar: { title: "احترام الحدود والخصوصية", topic: "الحدود والخصوصية", minutes: 5,
        paragraphs: ["تحتاج العلاقة الداعمة أيضًا إلى الموافقة والخصوصية. استأذن قبل مشاركة معلومات الشخص الخاصة أو إشراك شخص آخر، إلا إذا تطلّب خطر مباشر طلب مساعدة محلية عاجلة.", "قدّم خيارات وتقبّل الرفض متى أمكن. اليوميات والمحادثات الخاصة والتفاصيل الصحية تخص الشخص، وله أن يشاركها أو يحتفظ بها."],
        takeaway: "اطلب الإذن، ولا تشارك إلا ما وافق عليه الشخص، واحترم حدوده.",
        question: "ماذا تفعل قبل مشاركة قصة شخصية لشخص مع آخر؟", choices: ["تطلب إذنه وتوضح ما تنوي مشاركته.", "تشاركها إذا اعتقدت أن ذلك سيفيده.", "تنشرها دون ذكر اسمه."], answer: 0 }
    },
    {
      en: { title: "Caring for yourself while supporting others", topic: "Caregiver wellbeing", minutes: 4,
        paragraphs: ["Supporting someone can take time and emotional energy. Rest, relationships, and your own support matter too; taking care of yourself does not mean you care less.", "Set realistic limits on what you can offer. If you feel worn down, consider speaking with someone you trust or a qualified professional about support for yourself."],
        takeaway: "Choose sustainable ways to help and make room for your own wellbeing.",
        question: "Which statement about caring for yourself is true?", choices: ["It can help you offer support in a more sustainable way.", "It means you are abandoning the other person.", "It is only appropriate after every problem is solved."], answer: 0 },
      ar: { title: "العناية بنفسك أثناء دعم الآخرين", topic: "عافية مقدّم الدعم", minutes: 4,
        paragraphs: ["قد يتطلب دعم شخص ما وقتًا وطاقة عاطفية. الراحة والعلاقات وطلب الدعم لنفسك أمور مهمة أيضًا؛ والعناية بنفسك لا تعني أنك تهتم بدرجة أقل.", "ضع حدودًا واقعية لما تستطيع تقديمه. إذا شعرت بالإرهاق، فكّر في التحدث مع شخص تثق به أو مختص مؤهل حول الدعم الذي تحتاجه."],
        takeaway: "اختر طرقًا مستدامة للمساعدة واترك مساحة لعافيتك أنت أيضًا.",
        question: "أي عبارة صحيحة عن العناية بنفسك؟", choices: ["قد تساعدك على تقديم الدعم بطريقة أكثر استدامة.", "تعني أنك تتخلى عن الشخص الآخر.", "لا تناسبك إلا بعد حل كل المشكلات."], answer: 0 }
    },
    {
      en: { title: "Understanding depression", topic: "Understanding Depression", minutes: 5,
        paragraphs: ["Depression is a health condition that can affect mood, energy, sleep, concentration, and everyday activities. Experiences vary, and no single sign or short conversation can establish a diagnosis.", "If someone describes persistent distress, listen without judgment and ask what support they would welcome. A qualified health professional can discuss assessment and treatment options."],
        takeaway: "Be curious and compassionate. Do not diagnose; encourage professional support when the person is ready.", question: "What is a supportive response to ongoing low mood?", choices: ["Listen, ask what support feels helpful, and offer to help explore a qualified professional.", "Tell them they definitely have depression.", "Say they should be able to fix it by trying harder."], answer: 0, explanations: ["This respects the person's experience and offers a choice without diagnosing.", "Only a qualified professional can assess a condition; avoid assigning a diagnosis.", "Blame can increase shame and does not offer practical support."] },
      ar: { title: "فهم الاكتئاب", topic: "فهم الاكتئاب", minutes: 5,
        paragraphs: ["الاكتئاب حالة صحية قد تؤثر في المزاج والطاقة والنوم والتركيز والأنشطة اليومية. وتختلف التجارب، ولا تكفي علامة واحدة أو محادثة قصيرة لتشخيص الحالة.", "إذا وصف شخص ضيقًا مستمرًا، فاستمع إليه دون حكم واسأله عن نوع الدعم الذي يفضّله. يستطيع مختص صحي مؤهل مناقشة خيارات التقييم والعلاج."],
        takeaway: "استمع بتعاطف وفضول. لا تشخّص، وشجّع على الدعم المهني عندما يكون الشخص مستعدًا.", question: "ما الاستجابة الداعمة عند استمرار انخفاض المزاج؟", choices: ["استمع واسأل عن الدعم المفيد واعرض المساعدة في البحث عن مختص مؤهل.", "أخبره أن لديه اكتئابًا بالتأكيد.", "قل له إنه يستطيع حل الأمر إذا بذل جهدًا أكبر."], answer: 0, explanations: ["يحترم ذلك تجربة الشخص ويعرض خيارًا دون تشخيص.", "التقييم من اختصاص مختص مؤهل؛ تجنّب إطلاق التشخيصات.", "قد يزيد اللوم الشعور بالخجل ولا يقدم دعمًا عمليًا."] }
    },
    {
      en: { title: "Understanding anxiety", topic: "Understanding Anxiety", minutes: 5,
        paragraphs: ["Anxiety can involve worry, tension, or physical sensations, and its effects differ from person to person. A supporter cannot determine a diagnosis from visible signs alone.", "Ask calmly what the person is noticing and whether they would like company, practical help, or space. If anxiety is persistent or interfering with life, invite them to consider speaking with a qualified professional."],
        takeaway: "Ask what helps this person; avoid assumptions and quick fixes.", question: "How can you support someone who feels anxious?", choices: ["Ask what would help now and respect their choice.", "Tell them their fear is irrational.", "Make decisions for them without asking."], answer: 0, explanations: ["A calm question and choice-centered support respect the person's agency.", "Dismissing fear may make someone feel unheard.", "Ask first; taking control can undermine trust."] },
      ar: { title: "فهم القلق", topic: "فهم القلق", minutes: 5,
        paragraphs: ["قد يشمل القلق التوتر أو القلق المستمر أو أحاسيس جسدية، وتختلف آثاره بين الأشخاص. لا يستطيع مقدّم الدعم تحديد تشخيص اعتمادًا على العلامات الظاهرة وحدها.", "اسأل بهدوء عمّا يلاحظه الشخص وما إذا كان يفضّل الصحبة أو مساعدة عملية أو بعض المساحة. إذا استمر القلق أو أثّر في الحياة، فاقترح التفكير في التحدث إلى مختص مؤهل."],
        takeaway: "اسأل عمّا يساعد هذا الشخص، وتجنّب الافتراضات والحلول المتسرعة.", question: "كيف تدعم شخصًا يشعر بالقلق؟", choices: ["اسأله عمّا قد يفيده الآن واحترم اختياره.", "أخبره أن خوفه غير منطقي.", "اتخذ قرارات عنه دون سؤاله."], answer: 0, explanations: ["يحترم السؤال الهادئ والدعم القائم على الاختيار استقلالية الشخص.", "قد يشعر الشخص بأنه غير مسموع عندما تقلل من خوفه.", "استأذن أولًا؛ فالسيطرة قد تضعف الثقة."] }
    },
    {
      en: { title: "Crisis awareness and urgent help", topic: "Crisis Awareness", minutes: 5,
        paragraphs: ["If someone says they may not be able to stay safe or there is immediate danger, take them seriously. Ask directly what is happening, stay with them if it is safe, and involve trusted nearby support.", "Contact verified local emergency services or go to the nearest emergency department when danger may be immediate. Nafas is not an emergency service and does not monitor or dispatch help."],
        takeaway: "Use verified local emergency resources for immediate danger; this lesson cannot assess risk.", question: "What should you do when someone says they cannot stay safe right now?", choices: ["Take it seriously and contact local emergency help if danger may be immediate.", "Promise secrecy and wait until tomorrow.", "Use an online keyword test to decide whether the danger is real."], answer: 0, explanations: ["Immediate safety concerns call for prompt local professional or emergency help.", "A promise of secrecy or delay may prevent urgent support.", "Keyword tests cannot reliably assess individual risk."] },
      ar: { title: "الوعي بالأزمات وطلب المساعدة العاجلة", topic: "الوعي بالأزمات", minutes: 5,
        paragraphs: ["إذا قال شخص إنه قد لا يستطيع الحفاظ على سلامته أو كان هناك خطر فوري، فخذ كلامه بجدية. اسأله مباشرة عمّا يحدث، وابقَ معه إذا كان ذلك آمنًا، وأشرك دعمًا موثوقًا قريبًا.", "اتصل بخدمات الطوارئ المحلية الموثوقة أو توجّه إلى أقرب قسم طوارئ عندما يكون الخطر فوريًا. نفَس ليست خدمة طوارئ ولا تراقب الحالات أو ترسل المساعدة."],
        takeaway: "استخدم موارد الطوارئ المحلية الموثوقة عند الخطر الفوري؛ لا يستطيع هذا الدرس تقييم المخاطر.", question: "ماذا تفعل عندما يقول شخص إنه لا يستطيع الحفاظ على سلامته الآن؟", choices: ["خذ الأمر بجدية واتصل بالمساعدة المحلية إذا كان الخطر فوريًا.", "عِده بالسر وانتظر حتى الغد.", "استخدم اختبار كلمات عبر الإنترنت لتحديد ما إذا كان الخطر حقيقيًا."], answer: 0, explanations: ["تتطلب مخاوف السلامة الفورية طلب دعم مهني أو طارئ محلي بسرعة.", "قد يمنع الوعد بالسر أو التأخير الحصول على دعم عاجل.", "لا تستطيع اختبارات الكلمات تقييم مخاطر الفرد بشكل موثوق."] }
    }
  ];

  window.NafasAcademyContent = { lessons, text };
})();
