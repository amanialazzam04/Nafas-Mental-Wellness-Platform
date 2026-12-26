"use strict";
(() => {
  const scenarios = [
    {
      en: { title: "Supporting someone experiencing depression", topic: "Depression support", situation: "A close friend has seemed withdrawn and low for several weeks. They say daily tasks feel difficult, but they are not asking you to solve anything.", choices: [
        { text: "Thank them for telling you. Ask what kind of support would feel useful, and offer to help them find a qualified professional if they want.", helpful: true, feedback: "This response listens without diagnosing, gives your friend choice, and offers practical help without pressure. Ongoing distress may benefit from support by a qualified mental health professional." },
        { text: "Tell them to focus on the positives because other people have harder problems.", helpful: false, feedback: "Comparing or minimizing can make someone feel dismissed. Acknowledge that things feel difficult and ask what they need, without comparing their experience." },
        { text: "Promise that you can fix everything if they follow your advice.", helpful: false, feedback: "This puts pressure on both of you and promises more than anyone can guarantee. Offer one realistic form of support and encourage professional help when appropriate." }
      ] },
      ar: { title: "دعم شخص يمرّ بالاكتئاب", topic: "دعم من يمرّ بالاكتئاب", situation: "بدا صديق مقرّب منعزلًا ومنخفض المزاج لعدة أسابيع. يقول إن المهام اليومية أصبحت صعبة، لكنه لا يطلب منك حلّ كل شيء.", choices: [
        { text: "اشكره على إخبارك. اسأله عن نوع الدعم الذي يفضّله، واعرض مساعدته في العثور على مختص مؤهل إذا أراد.", helpful: true, feedback: "يستمع هذا الرد دون تشخيص، ويمنح صديقك حق الاختيار، ويعرض مساعدة عملية دون ضغط. قد يستفيد الضيق المستمر من دعم مختص نفسي مؤهل." },
        { text: "قل له أن يركّز على الإيجابيات لأن أشخاصًا آخرين يواجهون مشكلات أصعب.", helpful: false, feedback: "قد تجعل المقارنة أو التقليل من مشاعره الشخص يشعر بأن كلامه غير مسموع. اعترف بصعوبة ما يمر به واسأله عمّا يحتاج إليه دون مقارنة تجربته بالآخرين." },
        { text: "عِده بأنك ستصلح كل شيء إذا اتبع نصيحتك.", helpful: false, feedback: "يضع هذا الرد ضغطًا عليكما ويقدّم وعدًا لا يستطيع أحد ضمانه. اعرض مساعدة واقعية واحدة وشجّع على الاستعانة بمختص عند الحاجة." }
      ] }
    },
    {
      en: { title: "Supporting a teenager", topic: "Supporting teenagers", situation: "A teenager in your family has become quieter and spends more time alone. They say they do not want a lecture, but they may be open to a short conversation.", choices: [
        { text: "Ask if now is a good time to talk, listen calmly, and let them choose what they want to share.", helpful: true, feedback: "Asking permission and offering a calm, non-judgmental space respects a teenager's growing independence. Keep the door open and let them know support is available." },
        { text: "Demand to read their private messages so you can find out what is wrong.", helpful: false, feedback: "Demands for private messages can damage trust. Start with a respectful check-in. If you have a specific and immediate safety concern, involve an appropriate trusted adult or professional rather than investigating alone." },
        { text: "Tell them everyone feels this way at their age and they will get over it.", helpful: false, feedback: "This may dismiss their feelings and close the conversation. Acknowledge what you notice without assuming what it means, and ask how they would like you to support them." }
      ] },
      ar: { title: "دعم مراهق أو مراهقة", topic: "دعم المراهقين", situation: "أصبح مراهق في أسرتك أكثر هدوءًا ويقضي وقتًا أطول بمفرده. يقول إنه لا يريد محاضرة، لكنه قد يرحّب بمحادثة قصيرة.", choices: [
        { text: "اسأله إن كان الوقت مناسبًا للحديث، واستمع بهدوء واترك له اختيار ما يريد مشاركته.", helpful: true, feedback: "يحترم طلب الإذن وتوفير مساحة هادئة دون أحكام استقلال المراهق المتزايد. أبقِ باب الحديث مفتوحًا وأخبره أن الدعم متاح له." },
        { text: "أصرّ على قراءة رسائله الخاصة لتعرف ما المشكلة.", helpful: false, feedback: "قد تضر المطالبة بالاطلاع على الرسائل الخاصة بالثقة بينكما. ابدأ بسؤال محترم. وإذا كان لديك قلق محدد وفوري على السلامة، فأشرك شخصًا بالغًا موثوقًا أو مختصًا مناسبًا بدلًا من التصرف وحدك." },
        { text: "قل له إن الجميع يشعر بهذا في عمره وسيتجاوز الأمر.", helpful: false, feedback: "قد يقلل ذلك من مشاعره وينهي الحديث. أشر إلى ما لاحظته دون افتراض معناه، واسأله عن الطريقة التي يفضّل أن تدعمه بها." }
      ] }
    },
    {
      en: { title: "Listening when someone declines help", topic: "Respecting choice and listening", situation: "Someone you care about says they do not want advice or professional help right now, but they are willing to have you listen.", choices: [
        { text: "Give them a moment, then ask, “Would you like to tell me what feels most pressing?”", helpful: true, feedback: "An open question and a pause give the person room to explain in their own words. You can also ask whether they want listening, ideas, or practical help." },
        { text: "Interrupt with a list of everything you think they should do.", helpful: false, feedback: "A list of solutions can feel overwhelming before the person feels heard. Listen first and ask what kind of help they want." },
        { text: "Say, “I know exactly how you feel,” and tell a long story about yourself.", helpful: false, feedback: "You may mean to connect, but shifting attention to your own story can leave them unheard. Reflect what you heard and invite them to continue if they wish." }
      ] },
      ar: { title: "التدرّب على الاستماع الفعّال", topic: "الاستماع الفعّال", situation: "يقول شخص تهتم لأمره: «أشعر بالإرهاق ولا أعرف من أين أبدأ». ثم يصمت ويبدو غير متأكد مما سيقوله بعد ذلك.", choices: [
        { text: "امنحه لحظة، ثم اسأله عمّا يشغله أكثر الآن إذا أراد الحديث عنه.", helpful: true, feedback: "يمنح السؤال المفتوح والصمت الشخص مساحة لشرح ما يمر به بطريقته. ويمكنك أيضًا سؤاله إن كان يفضّل الاستماع أو الأفكار أو المساعدة العملية." },
        { text: "قاطعه بقائمة من الأمور التي تعتقد أنه يجب أن يفعلها.", helpful: false, feedback: "قد تزيد قائمة الحلول شعوره بالإرهاق قبل أن يحس بأنك استمعت إليه. استمع أولًا واسأله عن نوع المساعدة التي يريدها." },
        { text: "قل له إنك تعرف تمامًا ما يشعر به، ثم أخبره قصة طويلة عن نفسك.", helpful: false, feedback: "قد تقصد بذلك التقارب، لكن تحويل الحديث إلى قصتك قد يجعله يشعر بأنك لم تسمعه. أعد صياغة ما فهمته وادعه إلى المتابعة إن رغب." }
      ] }
    },
    {
      en: { title: "Respecting boundaries", topic: "Boundaries and privacy", situation: "A loved one says they are not ready to discuss a personal issue. You want to help and are considering asking another relative for details.", choices: [
        { text: "Respect their choice, let them know you are available, and ask before involving anyone else.", helpful: true, feedback: "This respects privacy and consent while keeping support available. Share personal information only with permission, except when immediate safety needs urgent local help." },
        { text: "Ask the other relative to tell you what happened, even if your loved one asked for privacy.", helpful: false, feedback: "Seeking private details without permission can break trust. You can offer support without knowing every detail; ask what they are comfortable sharing." },
        { text: "Insist that they explain now because you are worried.", helpful: false, feedback: "Concern does not remove a person's right to set boundaries. Explain that you care, ask what support is welcome, and leave space for a later conversation." }
      ] },
      ar: { title: "احترام الحدود الشخصية", topic: "الحدود والخصوصية", situation: "يقول شخص عزيز عليك إنه غير مستعد للحديث عن أمر شخصي. تريد مساعدته، وتفكر في سؤال أحد الأقارب عن التفاصيل.", choices: [
        { text: "احترم اختياره، وأخبره أنك متاح إذا احتاجك، واستأذنه قبل إشراك أي شخص آخر.", helpful: true, feedback: "يحترم هذا الرد الخصوصية والموافقة مع إبقاء الدعم متاحًا. لا تشارك المعلومات الشخصية دون إذن، إلا إذا تطلّب خطر مباشر طلب مساعدة محلية عاجلة." },
        { text: "اطلب من القريب الآخر أن يخبرك بما حدث، حتى لو طلب منك الشخص الحفاظ على خصوصيته.", helpful: false, feedback: "قد يؤدي طلب تفاصيل خاصة دون إذن إلى فقدان الثقة. يمكنك تقديم الدعم دون معرفة كل التفاصيل؛ اسأله عمّا يشعر بالارتياح لمشاركته." },
        { text: "أصرّ على أن يشرح لك الآن لأنك قلق عليه.", helpful: false, feedback: "لا يلغي القلق حق الشخص في وضع الحدود. وضّح أنك تهتم به، واسأله عن الدعم الذي يفضّله، واترك المجال للحديث لاحقًا." }
      ] }
    },
    {
      en: { title: "Responding to a concerning statement", topic: "Safety and getting help", situation: "A person says, “I don't think I can keep myself safe tonight,” and asks you not to tell anyone. This may require immediate support.", choices: [
        { text: "Take them seriously. Stay with them if safe, ask directly about immediate danger, and contact local emergency services or a trusted nearby adult/professional for urgent help.", helpful: true, feedback: "A statement about not being able to stay safe should be taken seriously. Do not promise secrecy. If there may be immediate danger, contact local emergency services or go to the nearest emergency department, and involve a trusted person nearby when safe. Nafas does not monitor or send alerts." },
        { text: "Promise to keep it secret and wait until tomorrow to see if they feel differently.", helpful: false, feedback: "Waiting or promising secrecy can leave someone without urgent support. Be caring and honest: explain that you need to involve help to keep them safe, and contact local emergency services if danger may be immediate." },
        { text: "Tell them they are probably just being dramatic and change the subject.", helpful: false, feedback: "Dismissing a concerning statement can increase isolation and miss an urgent need. Listen, take it seriously, and seek immediate professional or emergency help if they may not stay safe." }
      ] },
      ar: { title: "التعامل مع عبارة مثيرة للقلق", topic: "السلامة وطلب المساعدة", situation: "يقول شخص «لا أظن أنني أستطيع الحفاظ على سلامتي الليلة»، ويطلب منك ألا تخبر أحدًا. قد يتطلب هذا الموقف دعمًا فوريًا.", choices: [
        { text: "خذ كلامه بجدية. ابقَ معه إذا كان ذلك آمنًا، واسأله مباشرة عن وجود خطر فوري، واتصل بالطوارئ المحلية أو بشخص بالغ موثوق أو مختص قريب لطلب المساعدة العاجلة.", helpful: true, feedback: "يجب أخذ التصريح بعدم القدرة على الحفاظ على السلامة بجدية. لا تعده بالسرية. إذا كان هناك خطر فوري محتمل، فاتصل بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ، وأشرك شخصًا موثوقًا قريبًا إذا كان ذلك آمنًا. لا تراقب نفَس الأشخاص ولا ترسل تنبيهات." },
        { text: "عِده بالحفاظ على السر وانتظر حتى الغد لترى إن كان سيشعر بتحسن.", helpful: false, feedback: "قد يترك الانتظار أو الوعد بالسرية الشخص دون دعم عاجل. كن متعاطفًا وصريحًا: وضّح أنك بحاجة إلى إشراك المساعدة للحفاظ على سلامته، واتصل بالطوارئ المحلية إذا كان الخطر فوريًا." },
        { text: "قل له إنه يبالغ على الأرجح، ثم غيّر الموضوع.", helpful: false, feedback: "قد يزيد التقليل من عبارة مثيرة للقلق شعور الشخص بالعزلة ويؤدي إلى تفويت حاجة عاجلة. استمع وخذ كلامه بجدية واطلب مساعدة مختصة أو طارئة فورًا إذا لم يكن قادرًا على الحفاظ على سلامته." }
      ] }
    }
  ];
  const extraScenarios = [
    { category: "anxiety", en: { title: "Supporting someone with anxiety", topic: "Anxiety support", situation: "A loved one is worried about an upcoming appointment and says they feel overwhelmed.", choices: [
      { text: "Ask what would help right now, listen, and offer to help break the next step into smaller parts.", helpful: true, feedback: "This acknowledges the worry without dismissing it and offers practical support while leaving the choice with them." },
      { text: "Tell them there is nothing to worry about.", helpful: false, feedback: "Reassurance can feel dismissive when it skips over the person's concern. Ask what feels hardest and listen first." },
      { text: "Take over and make every decision for them.", helpful: false, feedback: "Taking control can reduce their sense of agency. Offer help with one step and ask what they prefer." }
    ] }, ar: { title: "دعم شخص يشعر بالقلق", topic: "دعم القلق", situation: "يشعر شخص عزيز بالقلق من موعد قادم ويقول إن الأمر يفوق قدرته.", choices: [
      { text: "اسأله عمّا قد يساعده الآن، واستمع إليه، واعرض تقسيم الخطوة التالية إلى أجزاء أصغر.", helpful: true, feedback: "يعترف هذا الرد بالقلق دون التقليل منه، ويعرض دعماً عملياً مع إبقاء القرار للشخص." },
      { text: "قل له إنه لا يوجد ما يدعو للقلق.", helpful: false, feedback: "قد يبدو الاطمئنان تقليلاً من القلق إذا تجاهل ما يشغل الشخص. اسأله عمّا يصعب عليه واستمع أولاً.", },
      { text: "تولَّ كل القرارات عنه.", helpful: false, feedback: "قد يقلل ذلك شعوره بالقدرة على الاختيار. اعرض المساعدة في خطوة واحدة واسأله عمّا يفضله." }
    ] } },
    { category: "professional-help", en: { title: "Encouraging professional support", topic: "Finding qualified help", situation: "A loved one has struggled for a while and is unsure about speaking with a professional.", choices: [
      { text: "Ask what concerns them, offer to look at qualified options together, and let them decide.", helpful: true, feedback: "Curiosity, practical help, and choice can make it easier to consider professional support without pressure." },
      { text: "Tell them they must book today or you will stop helping.", helpful: false, feedback: "Threats can damage trust. Explain your concern kindly and offer a manageable next step." },
      { text: "Tell them you can provide the same care as a professional.", helpful: false, feedback: "Loved ones can offer valuable support, but they cannot replace qualified care. You can help them explore options." }
    ] }, ar: { title: "التشجيع على طلب دعم مختص", topic: "العثور على مساعدة مؤهلة", situation: "يمر شخص عزيز بوقت صعب منذ مدة ويتردد في الحديث إلى مختص.", choices: [
      { text: "اسأله عمّا يقلقه، واعرض البحث معاً عن خيارات مؤهلة، واترك له القرار.", helpful: true, feedback: "يساعد الفضول والدعم العملي وحرية الاختيار على التفكير بالدعم المختص دون ضغط." },
      { text: "قل له إن عليه حجز موعد اليوم وإلا ستتوقف عن مساعدته.", helpful: false, feedback: "قد تضر التهديدات بالثقة. عبّر عن قلقك بلطف واعرض خطوة بسيطة." },
      { text: "قل له إنك تستطيع تقديم الرعاية نفسها التي يقدمها المختص.", helpful: false, feedback: "يمكن للمقرّبين تقديم دعم مهم، لكنهم لا يحلون محل الرعاية المؤهلة. اعرض المساعدة في استكشاف الخيارات." }
    ] } }
  ];
  extraScenarios.forEach((extra) => scenarios.push({ category: extra.category, en: extra.en, ar: extra.ar }));
  const scenarioCategories = ["depression", "social-withdrawal", "refuses-help", "boundaries", "urgent-situations", ...extraScenarios.map(item => item.category)];
  scenarios[2].ar.title = "الاستماع عندما يرفض شخص المساعدة";
  scenarios[2].ar.topic = "احترام الاختيار والإصغاء";
  scenarios[2].ar.situation = "يقول شخص تهتم لأمره إنه لا يريد النصائح أو المساعدة المهنية الآن، لكنه يقبل أن تستمع إليه.";


  window.NafasPracticeScenarios = { scenarios, categories: scenarioCategories };
})();
