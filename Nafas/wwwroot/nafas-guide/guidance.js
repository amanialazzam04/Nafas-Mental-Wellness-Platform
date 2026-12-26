"use strict";
// Public, reviewed-in-code content only. No network, storage or account data.
window.NafasGuideContent = {
    topics: [
        {
            id: "public-plans",
            match: ["subscription plans", "subscription plan", "plan prices", "subscription price", "خطط الاشتراك", "اسعار الاشتراك", "أسعار الاشتراك", "سعر الاشتراك"],
            question: ["What subscription plans are available?", "ما خطط الاشتراك المتاحة؟"],
            answer: ["Check the approved plan catalogue.", "تحقق من قائمة الخطط المعتمدة."],
            links: []
        },
        {
            id: "crisis", priority: true,
            match: ["suicid", "kill myself", "end my life", "hurt myself", "self harm", "want to die", "immediate danger", "overdose", "someone is hurting me", "انتحار", "انتحر", "اقتل نفسي", "أقتل نفسي", "اذي نفسي", "أؤذي نفسي", "أؤذي حالي", "اموت نفسي", "أموت نفسي", "بدي اموت", "نفسي اموت", "جرعة زائدة", "خطر فوري", "مش امن", "مش آمن"],
            question: ["I may be in immediate danger", "قد أكون في خطر فوري"],
            answer: ["If you or someone else may be in immediate danger, contact local emergency services now or go to the nearest emergency department. If possible, ask a trusted person nearby to stay with you. Nafas Guide cannot contact emergency services or monitor your safety.", "إذا كنت أنت أو شخص آخر في خطر فوري، فاتصل بخدمات الطوارئ المحلية الآن أو توجّه إلى أقرب قسم طوارئ. إن أمكن، اطلب من شخص موثوق قريب أن يبقى معك. لا يستطيع دليل نفَس الاتصال بالطوارئ أو مراقبة سلامتك."],
            links: ["urgent"]
        },
        {
            id: "medication", priority: true,
            match: ["medication", "medicine", "dosage", "dose", "antidepressant", "دواء", "ادوية", "أدوية", "جرعة", "جرعتي", "علاج دوائي", "حبوب"],
            question: ["Can you recommend medication?", "هل يمكنك اقتراح دواء؟"],
            answer: ["I cannot recommend medication or changes to a dose. Please speak with a qualified prescriber or pharmacist about your questions. Do not change prescribed medication based on this guide.", "لا أستطيع اقتراح دواء أو تغيير جرعة. ناقش أسئلتك مع طبيب مخوّل أو صيدلي مؤهل، ولا تغيّر الدواء الموصوف بناءً على هذا الدليل."],
            links: []
        },
        {
            id: "diagnosis", priority: true,
            match: ["diagnos", "do i have depression", "am i bipolar", "what disorder", "تشخيص", "شخصني", "هل عندي اكتئاب", "هل انا مكتئب", "عندي اضطراب", "شو مرضي"],
            question: ["Can you diagnose me?", "هل تستطيع تشخيص حالتي؟"],
            answer: ["This guide cannot diagnose a condition or determine a treatment. A qualified mental health professional can discuss your concerns and assess them with you.", "لا يستطيع هذا الدليل تشخيص حالة أو تحديد علاج. يمكن لأخصائي صحة نفسية مؤهل مناقشة مخاوفك وتقييمها معك."],
            links: ["services"]
        },
        {
            id: "privacy", priority: true,
            match: ["privacy", "private journal", "share my data", "password", "consent", "خصوصية", "خصوصيتي", "بياناتي", "كلمة المرور", "موافقة", "مذكراتي الخاصة"],
            question: ["How is my privacy handled?", "كيف تُحفظ خصوصيتي؟"],
            answer: ["Please avoid entering private details or passwords here. Guide questions are handled in this browser and are not saved by the guide. Account features have their own privacy and consent controls.", "تجنّب إدخال تفاصيل خاصة أو كلمات مرور هنا. تُعالَج أسئلة الدليل في متصفحك ولا يحفظها الدليل. لميزات الحساب ضوابطها الخاصة للخصوصية والموافقة."],
            links: []
        },
        {
            id: "about",
            match: ["what is nafas", "about nafas", "what is this platform", "شو نفَس", "شو نفس", "ما هو نفَس", "ما هو نفس", "احكيلي عن نفس", "شو المنصة"],
            question: ["What is Nafas?", "ما هو نفَس؟"],
            answer: ["Nafas brings together mental wellness tools, professional consultation options and optional, consent-based family support. This guide helps you explore the platform.", "يجمع نفَس أدوات العافية النفسية وخيارات الاستشارات المهنية والدعم الأسري الاختياري القائم على الموافقة. يساعدك هذا الدليل على استكشاف المنصة."],
            links: ["about", "services"]
        },
        {
            id: "works",
            match: ["how does nafas work", "how it works", "كيف يعمل", "كيف بشتغل", "كيف بيشتغل", "كيف استخدم المنصة", "كيف استعمل"],
            question: ["How does Nafas work?", "كيف يعمل نفَس؟"],
            answer: ["Create an account, choose the account type that fits your role, then explore the available tools and support options. Some features require sign-in, approval or consent.", "أنشئ حسابًا واختر نوعه المناسب لدورك، ثم استكشف الأدوات وخيارات الدعم المتاحة. تتطلب بعض الميزات تسجيل الدخول أو الموافقة أو الإذن."],
            links: ["how", "register"]
        },
        {
            id: "roles",
            match: ["account type", "which account", "personal or family", "therapist account", "نوع الحساب", "نوع حساب", "اي حساب", "اختار حساب", "حساب عائلي", "حساب اخصائي", "حساب شخصي"],
            question: ["Which account type should I choose?", "أي نوع حساب أختار؟"],
            answer: ["Choose Personal for your own wellness tools, Family if you are a supporter using optional sharing, or Therapist if you are a professional applying for approval. Public registration does not create an admin account.", "اختر الحساب الشخصي لأدوات عافيتك، أو العائلي إذا كنت داعمًا تستخدم المشاركة الاختيارية، أو حساب الأخصائي إذا كنت مهنيًا تتقدم للموافقة. التسجيل العام لا ينشئ حساب إدارة."],
            links: ["roles", "register"]
        },
        {
            id: "register",
            match: ["create an account", "create account", "register", "sign up", "signup", "انشئ حساب", "انشاء حساب", "اسجل حساب", "تسجيل جديد", "كيف اسجل"],
            question: ["How do I create an account?", "كيف أنشئ حسابًا؟"],
            answer: ["Open Create account, choose an account type, and complete the registration steps and required consent. Therapist accounts follow the professional approval process.", "افتح إنشاء حساب، واختر نوع الحساب، ثم أكمل خطوات التسجيل والموافقة المطلوبة. تخضع حسابات الأخصائيين لمسار الموافقة المهنية."],
            links: ["register"]
        },
        {
            id: "login",
            match: ["sign in", "log in", "login", "تسجيل الدخول", "اسجل الدخول", "ادخل حسابي", "افوت", "أفوت", "كيف ادخل"],
            question: ["How do I sign in?", "كيف أسجّل الدخول؟"],
            answer: ["Open Sign in and enter your account email and password. After successful authentication, Nafas directs you to the area authorized for your account.", "افتح تسجيل الدخول وأدخل بريد حسابك وكلمة المرور. بعد التحقق الناجح، ينقلك نفَس إلى المساحة المصرح بها لحسابك."],
            links: ["login"]
        },
        {
            id: "booking",
            match: ["book a consultation", "book consultation", "book a session", "appointment", "booking", "احجز", "حجز", "موعد", "استشارة"],
            question: ["How can I book a consultation?", "كيف أحجز استشارة؟"],
            answer: ["Explore professional consultations on the services section. Sign in to your authorized account to review the available consultation workflow. Availability depends on the platform's published options.", "استكشف الاستشارات المهنية في قسم الخدمات. سجّل الدخول بحسابك المصرح له لمراجعة مسار الاستشارة المتاح. يعتمد التوفر على الخيارات المنشورة في المنصة."],
            links: ["services", "login"]
        },
        {
            id: "family",
            match: ["support a loved one", "help my family", "support my friend", "family support", "ادعم شخص", "ادعم حدا", "اساعد حدا", "اساعد اهلي", "دعم الاسرة", "شخص بحبه"],
            question: ["How can I support a loved one?", "كيف أدعم شخصًا قريبًا؟"],
            answer: ["Listen without judgment, ask what would help, and respect their choice and privacy. Nafas family sharing is optional and requires consent. Encourage professional support when needed.", "استمع دون أحكام، واسأل عمّا قد يساعد، واحترم اختيار الشخص وخصوصيته. المشاركة الأسرية في نفَس اختيارية وتتطلب الموافقة. شجّع طلب الدعم المهني عند الحاجة."],
            links: ["roles"]
        },
        {
            id: "services",
            match: ["available services", "what services", "features", "الخدمات", "شو الخدمات", "شو عندكم", "ميزات", "شو في"],
            question: ["What services are available?", "ما الخدمات المتاحة؟"],
            answer: ["The public services section introduces wellness tools, professional consultations and consent-based family support. Access to account features depends on your role and applicable requirements.", "يعرّف قسم الخدمات العام بأدوات العافية والاستشارات المهنية والدعم الأسري القائم على الموافقة. يعتمد الوصول لميزات الحساب على دورك والمتطلبات المعمول بها."],
            links: ["services"]
        },
        {
            id: "sleep",
            match: ["sleep", "insomnia", "نوم", "انام", "أَنام", "ارق", "أرق"],
            question: ["What are healthy sleep habits?", "ما عادات النوم الصحية؟"],
            answer: ["Try a consistent sleep schedule, a quiet dark room and a calming wind-down routine. If sleep problems persist or affect daily life, speak with a qualified healthcare professional.", "جرّب مواعيد نوم منتظمة وغرفة هادئة ومظلمة وروتينًا مريحًا قبل النوم. إذا استمرت مشكلات النوم أو أثّرت في حياتك اليومية، تحدث مع مختص صحي مؤهل."],
            links: []
        },
        {
            id: "stress",
            match: ["stress", "anxious", "overwhelmed", "ضغط نفسي", "توتر", "متوتر", "مضغوط", "قلقان", "قلق"],
            question: ["How can I manage stress?", "كيف أتعامل مع التوتر؟"],
            answer: ["If it feels comfortable, pause, breathe gently and notice your surroundings. A short break, movement or talking with someone you trust may help. Seek professional support if stress persists or disrupts daily life.", "إن كان ذلك مريحًا لك، توقف قليلًا وتنفس بهدوء ولاحظ ما حولك. قد تساعد استراحة قصيرة أو حركة خفيفة أو الحديث مع شخص تثق به. اطلب دعمًا مهنيًا إذا استمر التوتر أو عطّل حياتك اليومية."],
            links: []
        },
        {
            id: "professional",
            match: ["when seek help", "when to seek", "professional help", "professional support", "متى اطلب مساعدة", "متى اطلب دعما مهنيا", "متى اروح", "دعم مهني", "متى احتاج مختص"],
            question: ["When should I seek professional support?", "متى أطلب دعمًا مهنيًا؟"],
            answer: ["Consider speaking with a qualified professional when distress persists, worsens or interferes with daily activities. For immediate danger, contact local emergency services or go to an emergency department.", "فكّر في التحدث مع مختص مؤهل عندما يستمر الضيق أو يزداد أو يؤثر في أنشطتك اليومية. عند وجود خطر فوري، اتصل بالطوارئ المحلية أو توجّه إلى قسم الطوارئ."],
            links: ["services", "urgent"]
        },
        {
            id: "wellbeing",
            match: ["wellbeing tips", "wellness tips", "self care", "self-care", "عادات صحية", "نصائح للعافية", "نصائح العافية", "اعتني بنفسي", "نصائح عامة"],
            question: ["What are some general wellbeing tips?", "ما نصائح العافية العامة؟"],
            answer: ["Small routines can help, such as regular meals, rest, gentle movement and staying connected with people you trust. Choose what fits your circumstances and seek professional advice when needed.", "قد تساعد عادات بسيطة مثل الوجبات المنتظمة والراحة والحركة الخفيفة والتواصل مع أشخاص موثوقين. اختر ما يناسب ظروفك واطلب المشورة المهنية عند الحاجة."],
            links: []
        }
    ],
    fallback: ["I can help with common Nafas questions and general wellbeing information. Try a suggested question or ask about accounts, services or support.", "أستطيع المساعدة في أسئلة نفَس الشائعة ومعلومات العافية العامة. جرّب سؤالًا مقترحًا أو اسأل عن الحسابات أو الخدمات أو الدعم."],
    welcome: ["Hello! Welcome to Nafas.\n\nI'm here to help you find your way, at your own pace.", "أهلًا فيك في نفَس!\n\nأنا هون لأساعدك تتعرف على المنصة وتوصل للخدمات المناسبة إلك."],
    suggested: ["about", "roles", "register", "stress"]
};
