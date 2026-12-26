"use strict";

(() => {
  const storageKey = "nafas.familyLanguage.v1";
  function accountLanguageKey() { const account = window.NafasFamilyState?.activeAccount?.(); return account?.role === "family" ? `nafas.family.v1:${account.email}:language` : storageKey; }
  const resources = {
    common: {
  "No verified subscription": "لا يوجد اشتراك موثّق",
  "Request plan": "طلب الخطة",
  "Private text messages": "الرسائل النصية الخاصة",
  "Messages are private to the care participants. This is not an emergency or continuously monitored service.": "الرسائل خاصة بطرفي علاقة الرعاية. هذه الخدمة ليست للطوارئ ولا تخضع للمراقبة المستمرة.",
  "Care relationship": "علاقة الرعاية",
  "Message": "الرسالة",
  "Send message": "إرسال الرسالة",
  "No care conversations are available.": "لا توجد محادثات رعاية متاحة.",
  "Message sent.": "تم إرسال الرسالة.",
  "Request failed": "تعذر إكمال الطلب",
  "No subscription": "لا يوجد اشتراك",
  "Unavailable": "غير متاح",
  "No approved plans available": "لا توجد خطط معتمدة متاحة",
  "Payment unavailable": "الدفع غير متاح",
  "Free services remain available. Sharing requires current consent and verified subscription activation.": "تبقى الخدمات المجانية متاحة. تتطلب المشاركة موافقة سارية وتفعيل اشتراك موثوقاً.",
  "Subscription status unavailable": "حالة الاشتراك غير متاحة",
  "Payment and trial activation are currently unavailable.": "الدفع وتفعيل الفترة التجريبية غير متاحين حالياً.",
  "Preferences saved.": "تم حفظ التفضيلات.",
  "Could not save or load your data. Please try again.": "تعذر حفظ بياناتك أو تحميلها. حاول مرة أخرى.",
  "No preference": "دون تفضيل",
  "emotional-wellbeing": "العافية العاطفية",
  "understand-feelings": "فهم المشاعر",
  "daily-habits": "العادات اليومية",
  "manage-stress": "إدارة التوتر",
  "professional-support": "الدعم المهني",
  "mindfulness": "اليقظة الذهنية",
  "relationships": "العلاقات",
  "sleep": "النوم",
  "emotions": "المشاعر",
  "breathing": "التنفس",
  "journaling": "التدوين",
  "movement": "الحركة",
  "listen": "الاستماع الداعم",
  "learn": "معلومات واضحة",
  "steps": "خطوات عملية",
  "Edit": "تعديل",
  "Remove": "إزالة",
  "Remove contact?": "هل تريد إزالة جهة الاتصال؟",
  "Saved.": "تم الحفظ.",

      "Family Dashboard | Nafas": "لوحة العائلة | نفَس", "Mental Health Academy | Nafas": "أكاديمية الصحة النفسية | نفَس",
      "Practice Conversations | Nafas": "تدريب على المحادثات | نفَس", "My Loved Ones | Nafas": "أحبائي | نفَس",
      "Shared Wellness | Nafas": "العافية المشتركة | نفَس", "Support & Guidance | Nafas": "الدعم والإرشاد | نفَس",
      "Consultations | Nafas": "الاستشارات | نفَس", "Help & Safety | Nafas": "المساعدة والسلامة | نفَس",
      "My Profile & Settings | Nafas": "ملفي الشخصي والإعدادات | نفَس",
      "FAMILY LEARNING · DEMO": "تعلّم الأسرة · عرض تجريبي", "No accounts connected": "لا توجد حسابات مرتبطة",
      "Mon": "الاثنين", "Tue": "الثلاثاء", "Wed": "الأربعاء", "Thu": "الخميس", "Fri": "الجمعة", "Sat": "السبت", "Sun": "الأحد",
      "Made with care by Nafas": "صُنع بعناية من نفَس",
      "Mon": "الاثنين", "Tue": "الثلاثاء", "Wed": "الأربعاء", "Thu": "الخميس", "Fri": "الجمعة", "Sat": "السبت", "Sun": "الأحد",
      "Made with care by Nafas": "صُنع بعناية من نفَس",
      "Family Dashboard | Nafas": "لوحة العائلة | نفَس", "Mental Health Academy | Nafas": "أكاديمية الصحة النفسية | نفَس",
      "Practice Conversations | Nafas": "تدريب على المحادثات | نفَس", "My Loved Ones | Nafas": "أحبائي | نفَس",
      "Shared Wellness | Nafas": "العافية المشتركة | نفَس", "Support & Guidance | Nafas": "الدعم والإرشاد | نفَس",
      "Consultations | Nafas": "الاستشارات | نفَس", "Help & Safety | Nafas": "المساعدة والسلامة | نفَس",
      "My Profile & Settings | Nafas": "ملفي الشخصي والإعدادات | نفَس",
      "FAMILY LEARNING · DEMO": "تعلّم الأسرة · عرض تجريبي", "Practice at your own pace": "تدرّب حسب وتيرتك",
      "Choose a situation, consider three possible responses, and read the educational feedback. You can retry or continue at any time.": "اختر موقفًا، وفكّر في ثلاثة ردود ممكنة، ثم اقرأ الملاحظات التثقيفية. يمكنك إعادة المحاولة أو المتابعة في أي وقت.",
      "Scenarios explored": "سيناريوهات تم استكشافها", "This is an educational demonstration, not a clinical assessment. If someone may be in immediate danger, contact local emergency services or go to the nearest emergency department. Nafas does not monitor conversations or send alerts.": "هذا عرض تثقيفي وليس تقييمًا سريريًا. إذا كان شخص ما في خطر فوري، فاتصل بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ. لا تراقب نفَس المحادثات ولا ترسل تنبيهات.",
      "Dashboard": "لوحة العائلة", "Family Dashboard": "لوحة العائلة", "Family Space": "مساحة العائلة",
      "Family Portal": "بوابة العائلة", "FAMILY SPACE": "مساحة العائلة", "FAMILY DASHBOARD": "لوحة العائلة",
      "Mental Health Academy": "أكاديمية الصحة النفسية", "AI Family Guidance": "إرشاد الأسرة بالذكاء الاصطناعي",
      "Practice Conversations": "تدريب على المحادثات", "My Loved Ones": "أحبائي",
      "Family Consultations": "استشارات الأسرة", "Consultations": "الاستشارات",
      "Safety & Crisis Guidance": "إرشادات السلامة والأزمات", "Help & Safety": "المساعدة والسلامة",
      "My Profile & Settings": "ملفي الشخصي والإعدادات", "Support & Guidance": "الدعم والإرشاد",
      "Your selected supporting role and learning goals are saved to your Nafas account.": "يُحفظ الدور الذي اخترته وأهداف التعلّم في حسابك على نفَس.",
      "Could not save your onboarding progress. Please try again.": "تعذّر حفظ تقدم الإعداد. يُرجى المحاولة مرة أخرى.",
      "Shared Wellness": "العافية المشتركة", "Care for yourself, too.": "اعتنِ بنفسك أيضًا.",
      "Supporting someone can be a lot to carry. Your wellbeing matters as well.": "قد يكون دعم شخص آخر عبئًا كبيرًا. عافيتك مهمة أيضًا.",
      "Visit Help & Safety": "زيارة المساعدة والسلامة", "Visit Safety & Crisis Guidance": "زيارة إرشادات السلامة والأزمات",
      "Back to Role Selection": "العودة إلى اختيار الدور", "Toggle Family Portal navigation": "فتح أو إغلاق قائمة بوابة العائلة",
      "Language": "اللغة", "Family Portal navigation": "التنقل في بوابة العائلة",
      "Return to Role Selection": "العودة إلى اختيار الدور", "Nafas Homepage": "الصفحة الرئيسية لنفَس",
      "Open guidance": "فتح الإرشاد", "Open connections": "فتح الاتصالات", "Review connections": "مراجعة الاتصالات",
      "Open consultations": "فتح الاستشارات", "Open Shared Wellness": "فتح العافية المشتركة",
      "Review connection status": "مراجعة حالة الاتصال", "→": "←", "Explore supportive guidance": "استكشاف الإرشاد الداعم",
      "Welcome to Family Space | Nafas": "مرحبًا بك في مساحة العائلة | نفَس",
      "A welcoming space for supporters": "مساحة ترحّب بكل من يقدّم الدعم",
      "Sign out": "تسجيل الخروج", "Urgent support": "الدعم العاجل",
      "Browser storage is unavailable. Please enable it to keep your optional answers, or contact support.": "تخزين المتصفح غير متاح. فعّله للاحتفاظ بإجاباتك الاختيارية أو تواصل مع الدعم.",
      "Your optional answers are saved in this browser. Nafas stores only the language preference and onboarding completion date in the profile.": "تُحفظ إجاباتك الاختيارية في هذا المتصفح. تحفظ نفَس في ملفك تفضيل اللغة وتاريخ إكمال الإعداد فقط.",
      "Welcome, {name}.": "مرحبًا، {name}.",
      "Welcome, friend.": "مرحبًا بك.",
      "Learn about mental health, practise supportive conversations and explore guidance. You can use every general resource without connecting to another account.": "تعرّف على الصحة النفسية وتدرّب على المحادثات الداعمة واستكشف الإرشاد. يمكنك استخدام جميع الموارد العامة دون ربط حساب آخر.",
      "Step {step} of 4": "الخطوة {step} من ٤",
      "Who brings you here?": "من الذي أتى بك إلى هنا؟",
      "There is no single kind of supporter. Choose the closest fit, or come simply to learn.": "يقدّم الدعم أشخاص من خلفيات مختلفة. اختر الأقرب إليك، أو اختر التعلّم فقط.",
      "A family member": "أحد أفراد العائلة", "A friend": "صديق", "A partner": "شريك", "Someone else": "شخص آخر", "I am here to learn": "أنا هنا للتعلّم",
      "What would you like to learn?": "ما الموضوع الذي ترغب في تعلّمه؟", "Choose any topics that matter to you.": "اختر أي موضوع يهمك.",
      "Understanding depression": "فهم الاكتئاب", "Understanding anxiety": "فهم القلق", "Improving communication": "تحسين التواصل", "Providing emotional support": "تقديم الدعم العاطفي", "Understanding crisis situations": "فهم حالات الأزمات", "Taking care of myself while supporting others": "الاعتناء بنفسي أثناء دعم الآخرين",
      "Connect with a loved one?": "هل ترغب في ربط حساب شخص عزيز؟",
      "Connecting is optional. A Family Subscription is required to establish new connections and access authorized shared wellness summaries. Your learning and guidance remain free.": "الربط اختياري. يلزم اشتراك العائلة لإتمام اتصالات جديدة والوصول إلى ملخصات العافية المصرح بها. يظل التعلّم والإرشاد مجانيين.",
      "Plan details are not configured in this demo.": "تفاصيل الخطة غير مهيأة في هذا العرض التجريبي.", "You can review the connection workflow later from My Loved Ones. No price is assumed or charged.": "يمكنك مراجعة خطوات الربط لاحقًا من صفحة أحبائي. لا توجد أسعار مفترضة أو رسوم.",
      "Back": "السابق", "Next": "التالي", "Skip": "تخطّي", "Skip connection": "تخطّي الربط", "Finish": "إنهاء", "Choose an option, or use Skip to continue.": "اختر خيارًا أو استخدم «تخطّي» للمتابعة.",
      "Demo onboarding · Your answers are saved in this browser for your account.": "إعداد تجريبي · تُحفظ إجاباتك في هذا المتصفح لحسابك.",
      "FAMILY SUBSCRIPTION": "اشتراك العائلة", "My Subscription": "اشتراكي", "Choose a plan": "اختر خطة", "Monthly": "شهري", "Yearly": "سنوي", "Price not configured": "السعر غير مهيأ", "Plan not configured": "الخطة غير مهيأة", "Subscribe (Demo)": "اشترك (تجريبي)", "Renew plan (Demo)": "جدّد الخطة (تجريبي)", "Payment history": "سجل الدفعات", "Demo subscription management only. No price is approved or configured, and no payment has been processed.": "إدارة اشتراك تجريبية فقط. لم يُعتمد أو يُهيأ أي سعر ولم تتم معالجة أي دفعة.", "My Support Corner": "مساحة الدعم الخاصة بك", "Little reminders that you're cared for.": "تذكيرات صغيرة بأن هناك من يهتم بك.", "Your Support Corner": "مساحة الدعم الخاصة بك", "View All Support Messages": "عرض كل رسائل الدعم", "No support messages yet. Notes appear here only when an accepted connection has your permission.": "لا توجد رسائل دعم بعد. لا تظهر الملاحظات إلا عند موافقتك على استقبالها من اتصال مقبول."
    },
    dashboard: {
      "Support, with their permission.": "الدعم بموافقتهم.",
      "See only the updates your loved one has chosen to share with you.": "اطّلع فقط على التحديثات التي اختار من تحب مشاركتها معك.",
      "No family data connected": "لا توجد بيانات عائلية مرتبطة", "Connected with consent": "متصل بموافقة",
      "A SPACE FOR FAMILY SUPPORT": "مساحة لدعم الأسرة", "Start with listening and care.": "ابدأ بالاستماع والاهتمام.",
      "Nafas keeps personal wellbeing information private unless a person chooses to share specific updates. Connect with a loved one to see any information they have consented to share.": "تحافظ نفَس على خصوصية معلومات العافية الشخصية ما لم يختر الشخص مشاركة تحديثات محددة. اربط حسابك بشخص عزيز عليك للاطلاع على ما وافق على مشاركته.",
      "CONNECTED LOVED ONES": "الأحباء المرتبطون", "No accounts connected": "لا توجد حسابات مرتبطة",
      "SHARING UPDATES": "التحديثات المشتركة", "No one has shared updates": "لم يشارك أحد تحديثات",
      "SHARING STATUS": "حالة المشاركة", "Not connected": "غير مرتبط", "Consent is controlled by each Personal User": "كل مستخدم شخصي يتحكم بموافقته",
      "NEXT STEP": "الخطوة التالية", "Connect with a loved one": "اربط حسابك بشخص عزيز عليك", "Review connection options": "مراجعة خيارات الاتصال",
      "CONSENTED UPDATES": "تحديثات بموافقة أصحابها", "Updates from loved ones": "تحديثات الأحباء",
      "No updates have been shared": "لم تتم مشاركة أي تحديثات", "There are no connected accounts or consented updates in this demo. Private journals and AI conversations are never available here.": "لا توجد حسابات مرتبطة أو تحديثات مشتركة في هذا العرض التجريبي. لا تظهر اليوميات الخاصة أو محادثات الذكاء الاصطناعي هنا أبدًا.",
      "WEEKLY MOOD": "المزاج الأسبوعي", "Shared mood trends": "اتجاهات المزاج المشتركة", "No shared mood data": "لا توجد بيانات مزاج مشتركة",
      "Weekly trends appear only when a Personal User connects and explicitly enables mood sharing.": "تظهر الاتجاهات الأسبوعية فقط عندما يربط مستخدم شخصي حسابه ويفعّل مشاركة المزاج صراحةً.",
      "Fictional sample preview.": "معاينة افتراضية توضيحية.", "This example is not connected to a person and is not real wellbeing data.": "هذا المثال غير مرتبط بأي شخص ولا يمثل بيانات عافية حقيقية.",
      "Fictional sample · Monday–Sunday · Bar heights are illustrative only. No private notes, journal entries, or AI conversations.": "عينة افتراضية · من الاثنين إلى الأحد · ارتفاع الأعمدة للتوضيح فقط. لا تتضمن ملاحظات أو يوميات أو محادثات ذكاء اصطناعي خاصة.",
      "Preview a sample trend (demo only)": "معاينة اتجاه نموذجي (عرض تجريبي فقط)", "This local preview does not enable real sharing or change another person's settings.": "هذه المعاينة المحلية لا تفعّل مشاركة حقيقية ولا تغيّر إعدادات أي شخص.",
      "FAMILY & SUPPORT SERVICES": "خدمات الأسرة والدعم", "Choose a service": "اختر خدمة",
      "Explore the learning area.": "استكشف مساحة التعلّم.", "Coming soon · Open overview →": "قريبًا · فتح النظرة العامة ←",
      "Get general educational ideas for supporting someone.": "احصل على أفكار تثقيفية عامة لدعم شخص ما.",
      "Prepare for supportive conversations.": "استعد لمحادثات داعمة.", "Review connection requests and consent.": "راجع طلبات الاتصال والموافقة.",
      "Review sample consultation information.": "اطّلع على معلومات استشارات نموذجية.", "Read safety guidance and support resources.": "اقرأ إرشادات السلامة وموارد الدعم.",
      "Open overview": "فتح النظرة العامة", "Open connections": "فتح الاتصالات", "Open consultations": "فتح الاستشارات",
      "Open guidance": "فتح الإرشاد", "RECENT ACTIVITY": "النشاط الأخير", "Connection and sharing activity": "نشاط الاتصالات والمشاركة",
      "No permitted activity to show": "لا يوجد نشاط مصرح بعرضه", "Connection or sharing activity will appear here only when the service provides an authorized record. None is available in this demo.": "سيظهر نشاط الاتصال أو المشاركة عند توفر سجل مصرح به من الخدمة. لا يوجد سجل متاح في هذا العرض التجريبي.",
      "Privacy comes first.": "الخصوصية أولًا.", "Only information explicitly shared by a Personal User can appear in this portal. Consider asking what kind of support they would welcome.": "لا تظهر في هذه البوابة إلا المعلومات التي شاركها المستخدم الشخصي صراحةً. اسأله عن نوع الدعم الذي يفضّله.",
      "Welcome. Start with listening and care. Nafas keeps personal wellbeing information private unless a person chooses to share specific updates.": "مرحبًا بك. ابدأ بالاستماع والاهتمام. تحافظ نفَس على خصوصية معلومات العافية ما لم يختر الشخص مشاركة تحديثات محددة.",
      "Connected loved one": "شخص عزيز مرتبط", "Connected loved ones": "أشخاص أعزاء مرتبطون", "Connections with authorized summary data": "اتصالات تتوفر لها بيانات ملخصة مصرح بها",
      "Family subscription:": "الاشتراك العائلي:", "No subscription": "لا يوجد اشتراك", "Subscription required": "يتطلب اشتراكًا", "Subscription expired": "انتهى الاشتراك", "Verification unavailable": "تعذر التحقق من الاشتراك", "Pending": "قيد الانتظار", "Cancelled": "ملغى", "Active": "نشط",
      "Shared data available": "تتوفر بيانات مشتركة", "No accepted connections": "لا توجد اتصالات مقبولة", "Permission not granted": "لم يُمنح الإذن", "No wellness records available": "لا توجد سجلات عافية متاحة",
      "incoming": "واردة", "outgoing": "صادرة", "Consultation requests and sessions": "طلبات الاستشارة والجلسات", "No consultation requests have been submitted.": "لم يتم إرسال طلبات استشارة.", "Not recorded": "غير مسجل", "No confirmed sessions scheduled.": "لا توجد جلسات مؤكدة مجدولة.", "Beneficiary consent:": "موافقة المستفيد:", "Confirmed session ·": "جلسة مؤكدة ·", "A preferred time in a request is not a confirmed appointment. Session times shown here come only from a scheduled session record for your own request.": "الوقت المفضل في الطلب لا يُعد موعدًا مؤكدًا. لا تظهر هنا إلا مواعيد الجلسات المجدولة لطلبك الشخصي.",
      "Weekly mood summary:": "ملخص المزاج الأسبوعي:", "Activity summary:": "ملخص الأنشطة:", "Completed activities in the previous 7 days:": "الأنشطة المكتملة خلال الأيام السبعة السابقة:", "No chart is available": "لا يتوفر مخطط", "The dashboard shows approved aggregate counts only. No daily detail, reflection, or private record is displayed.": "تعرض اللوحة الأعداد الإجمالية المصرح بها فقط. لا تعرض تفاصيل يومية أو تأملات أو سجلات خاصة.", "Mood and activity summaries each require the Personal User's current consent and an eligible Family subscription. Absence of wellness records does not indicate wellbeing.": "يتطلب كل من ملخص المزاج والأنشطة موافقة سارية من المستخدم الشخصي واشتراكًا عائليًا مؤهلًا. عدم وجود سجلات عافية لا يدل على حالة العافية.",
      "Today's support message allowance": "حد رسائل الدعم لليوم", "No accepted connection currently has Support Messages permission.": "لا يوجد حاليًا اتصال مقبول لديه إذن رسائل الدعم.", "sent today": "أُرسلت اليوم", "remaining today": "متبقية اليوم", "maximum 3 per connection, UTC": "بحد أقصى 3 لكل اتصال وفق توقيت UTC", "Review connections and support": "مراجعة الاتصالات والدعم",
      "General educational ideas; automated AI guidance is not connected.": "أفكار تثقيفية عامة؛ الإرشاد الآلي بالذكاء الاصطناعي غير متصل.", "Explore practice": "استكشف التدريب", "Review your request status and service availability.": "راجع حالة طلبك ومدى توفر الخدمة.",
      "YOUR FAMILY PROFILE": "ملفك العائلي", "Your support focus": "مجال الدعم الذي اخترته", "Onboarding:": "الإعداد الأولي:", "Completed": "مكتمل", "Not completed": "غير مكتمل", "Supporting role:": "دورك الداعم:", "Selected goals:": "الأهداف المختارة:", "No optional onboarding preferences were saved.": "لم تُحفظ تفضيلات إعداد اختيارية.", "Review profile and settings": "مراجعة الملف الشخصي والإعدادات", "No separate activity log is available": "لا يتوفر سجل مستقل للنشاط", "Recent permitted account events are listed in Notifications. This area does not show private journals, AI conversations, or clinical information.": "تُعرض أحداث الحساب المسموح بها ضمن الإشعارات. ولا تعرض هذه المساحة اليوميات الخاصة أو محادثات الذكاء الاصطناعي أو المعلومات السريرية.",
      "No family data connected": "لا توجد بيانات عائلية مرتبطة", "Connected loved ones": "الأحباء المرتبطون",
      "Latest mood check-in shared: {mood}": "آخر مزاج تمت مشاركته: {mood}",
      "Daily self-care check-ins completed: {done} of {total}": "أنشطة العناية اليومية المكتملة: {done} من {total}",
      "{count} activities": "{count} أنشطة"
    },
    lovedOnes: {
      "You can use all general Family resources without connecting. A connection becomes active only after the Personal User accepts.": "يمكنك استخدام موارد العائلة العامة دون ربط حساب. لا يصبح الاتصال نشطًا إلا بعد موافقة المستخدم الشخصي.",
      "Session status": "حالة الجلسة",
      "Requests you send will appear here.": "ستظهر الطلبات التي ترسلها هنا.",
      "A request or connection for this account is already active.": "يوجد طلب أو اتصال نشط لهذا الحساب بالفعل.",
      "There is already an active request or connection for this account.": "يوجد طلب أو اتصال نشط لهذا الحساب بالفعل.",
      "Cancel this request?": "هل تريد إلغاء هذا الطلب?",
      "Revoke this Family connection? Their access to any shared demo summary will stop.": "هل تريد إلغاء اتصال العائلة؟ سيتوقف وصولهم إلى أي ملخص تجريبي تمت مشاركته.",
      "Connection accepted with the categories you selected. Shared updates remain optional.": "تم قبول الاتصال بالفئات التي اخترتها. تبقى مشاركة التحديثات اختيارية.",
      "Connection accepted with no wellbeing updates shared.": "تم قبول الاتصال دون مشاركة تحديثات العافية.",
      "Request declined. No information was shared.": "تم رفض الطلب. لم تتم مشاركة أي معلومات.",
      "Sharing choice saved in this browser. Only the selected summary fields are included.": "حُفظ خيار المشاركة في هذا المتصفح. يتضمن فقط حقول الملخص المحددة.",
      "Sharing is off. No wellbeing update is available to this family member.": "المشاركة متوقفة. لا تتوفر تحديثات عافية لهذا الفرد من الأسرة.",
      "Browser storage is unavailable; your choice was not saved.": "تخزين المتصفح غير متاح؛ لم يتم حفظ اختيارك.",
      "Connection revoked. No wellbeing data is shared with this Family member.": "أُلغي الاتصال. لا تتم مشاركة بيانات عافية مع فرد الأسرة هذا.",
      "Mood notes, journals, AI conversations, and private messages are never shared.": "لا تتم مشاركة ملاحظات المزاج أو اليوميات أو محادثات الذكاء الاصطناعي أو الرسائل الخاصة أبدًا.",
      "CONNECTIONS & PERMISSIONS": "الاتصالات والأذونات", "Connections and sharing are controlled by each person from their own Personal User account.": "يتحكم كل شخص بالاتصال والمشاركة من حسابه الشخصي.",
      "CONSENT-BASED UPDATES": "تحديثات بموافقة أصحابها", "View only wellbeing updates that a Personal User has explicitly chosen to share.": "اطّلع فقط على تحديثات العافية التي اختار المستخدم الشخصي مشاركتها صراحةً.",
      "CONNECTED PEOPLE": "الأشخاص المرتبطون", "Your family connections": "اتصالاتك العائلية", "No loved ones connected yet": "لا يوجد أحباء مرتبطون بعد",
      "You can use guidance, resources, and consultation information without a connection. Connections are optional and require the Personal User's consent.": "يمكنك استخدام الإرشادات والموارد ومعلومات الاستشارات دون ربط حساب. الاتصال اختياري ويتطلب موافقة المستخدم الشخصي.",
      "See how shared wellness works": "تعرّف على آلية العافية المشتركة", "CONNECTION REQUEST": "طلب اتصال", "Connect with a loved one": "اربط حسابك بشخص عزيز عليك",
      "Enter the Personal User's demo account email. The request is stored locally and will appear when they sign in. They must explicitly accept and choose sharing permissions before any information is available.": "أدخل البريد الإلكتروني لحساب المستخدم الشخصي التجريبي. يُحفظ الطلب محليًا ويظهر عند تسجيل دخوله. يجب أن يقبل الطلب ويختار أذونات المشاركة قبل إتاحة أي معلومات.",
      "Loved one's display name": "اسم الشخص العزيز", "Loved one's email address": "البريد الإلكتروني للشخص العزيز", "Send demo request": "إرسال طلب تجريبي", "Clear form": "مسح النموذج",
      "Frontend demo only · Stored in this browser. No notification is sent; sharing stays off until the Personal User accepts and selects permissions.": "عرض واجهة تجريبي فقط · يُحفظ في هذا المتصفح. لا يُرسل أي إشعار، وتبقى المشاركة متوقفة حتى يقبل المستخدم الشخصي ويحدد الأذونات.",
      "REQUEST STATUS": "حالة الطلب", "Incoming and outgoing requests": "الطلبات الواردة والصادرة", "No requests available": "لا توجد طلبات متاحة",
      "Your locally recorded requests and their status will appear here.": "ستظهر هنا الطلبات المسجلة محليًا وحالتها.", "SHARING STATUS": "حالة المشاركة",
      "Consent and sharing settings": "إعدادات الموافقة والمشاركة", "Consent belongs to the Personal User": "الموافقة بيد المستخدم الشخصي",
      "Each person chooses whether to connect and which wellbeing updates, if any, to share.": "يختار كل شخص ما إذا كان يريد الاتصال، وأي تحديثات عافية يرغب في مشاركتها.",
      "Not shared": "غير مشارك", "Mood trends": "اتجاهات المزاج", "Available only when a Personal User explicitly enables mood sharing.": "تتوفر فقط عندما يفعّل المستخدم الشخصي مشاركة المزاج صراحةً.",
      "Private journals and AI conversations": "اليوميات الخاصة ومحادثات الذكاء الاصطناعي", "These remain private and are not available to family members.": "تبقى هذه المعلومات خاصة وغير متاحة لأفراد الأسرة.",
      "Private": "خاص", "Connection and consent management are not connected to a backend in this demonstration.": "إدارة الاتصالات والموافقة غير مرتبطة بخادم في هذا العرض التجريبي.",
      "Connected with consent": "متصل بموافقة", "Awaiting Personal User response": "بانتظار رد المستخدم الشخصي", "Accepted with consent": "مقبول بموافقة",
      "Declined": "مرفوض", "Cancelled": "ملغى", "Sharing revoked by Personal User": "ألغى المستخدم الشخصي المشاركة",
      "No optional information is currently shared.": "لا توجد معلومات اختيارية مشتركة حاليًا.", "Shared with you: {items}": "المعلومات المشتركة معك: {items}",
      "Sign in with a Family demo account to send a request.": "سجّل الدخول بحساب عائلة تجريبي لإرسال طلب.",
      "Choose the Personal User's account email, not your Family account.": "أدخل البريد الإلكتروني لحساب المستخدم الشخصي، وليس حساب العائلة.",
      "A request or connection for this account is already active.": "يوجد طلب أو اتصال نشط لهذا الحساب بالفعل.",
      "Browser storage is unavailable; the demo request was not recorded.": "تخزين المتصفح غير متاح؛ لم يُسجّل الطلب التجريبي.",
      "Demo request recorded in this browser. No notification was sent. The Personal User must accept and select permissions.": "سُجّل الطلب التجريبي في هذا المتصفح. لم يُرسل أي إشعار. يجب أن يقبل المستخدم الشخصي الطلب ويحدد الأذونات.",
      "Cancel request": "إلغاء الطلب", "Accept connection": "قبول الاتصال", "Reject": "رفض", "Save sharing choice": "حفظ خيارات المشاركة",
      "Revoke connection and sharing": "إلغاء الاتصال والمشاركة", "Connected with consent": "تم الاتصال بموافقة",
      "No loved ones are connected yet.": "لا يوجد أحباء مرتبطون بعد.",
      "Your family connections": "اتصالاتك العائلية", "No loved ones connected yet": "لا يوجد أشخاص مرتبطون بعد",
      "You can use guidance, resources, and consultation information without a connection. Connections are optional and do not enable data sharing.": "يمكنك استخدام الإرشاد والموارد ومعلومات الاستشارات دون إنشاء اتصال. الاتصالات اختيارية ولا تتيح مشاركة البيانات.",
      "Enter the Personal User's email address. The other person must accept the request. Connecting never enables data sharing.": "أدخل البريد الإلكتروني للمستخدم الشخصي. يجب أن يقبل الطرف الآخر الطلب. إنشاء الاتصال لا يتيح مشاركة البيانات.",
      "Personal User email address": "البريد الإلكتروني للمستخدم الشخصي", "Send connection request": "إرسال طلب اتصال",
      "Request processed. If the email belongs to an eligible account, it will appear in your requests.": "تمت معالجة الطلب. إذا كان البريد مرتبطًا بحساب مؤهل، فسيظهر ضمن طلباتك.",
      "Connection request updated.": "تم تحديث طلب الاتصال.", "The connection request could not be updated. Refresh and try again.": "تعذر تحديث طلب الاتصال. حدّث الصفحة ثم حاول مجددًا.",
      "Incoming and outgoing requests": "الطلبات الواردة والصادرة", "No requests available": "لا توجد طلبات حاليًا",
      "Connection requests you send or receive will appear here.": "ستظهر هنا طلبات الاتصال التي ترسلها أو تتلقاها.",
      "Request sent": "تم إرسال الطلب",
      "Accepted": "مقبول", "Pending": "قيد الانتظار", "Rejected": "مرفوض", "Cancelled": "ملغى", "Revoked": "منتهي",
      "Revoke connection": "إنهاء الاتصال", "Cancel request": "إلغاء الطلب", "Accept connection": "قبول الاتصال",
      "A connection does not grant access to any personal information. Sharing permissions are managed separately by the Personal User.": "الاتصال لا يتيح الوصول إلى أي معلومات شخصية. يدير المستخدم الشخصي أذونات المشاركة بصورة مستقلة."
    },
    sharedWellness: {
      "ONLY WHAT THEY CHOOSE TO SHARE": "فقط ما يختارون مشاركته", "This view is reserved for wellbeing information a Personal User has explicitly chosen to share.": "تُعرض هنا معلومات العافية التي اختار المستخدم الشخصي مشاركتها صراحةً.",
      "Private by default.": "الخصوصية هي الوضع الافتراضي.", "Only selected mood summaries or daily self-care completion counts can appear here. Personal journals, notes, and AI conversations are never displayed in the Family Portal.": "قد تظهر هنا ملخصات المزاج أو أعداد أنشطة العناية اليومية التي تم اختيارها فقط. لا تظهر اليوميات أو الملاحظات الشخصية أو محادثات الذكاء الاصطناعي في بوابة العائلة أبدًا.",
      "SHARED WITH YOU": "ما تمت مشاركته معك", "Wellbeing updates": "تحديثات العافية", "No shared data": "لا توجد بيانات مشتركة",
      "Connected person:": "الشخص المرتبط:", "Shared categories:": "فئات المشاركة:", "Last update:": "آخر تحديث:",
      "Nothing has been shared with this account": "لم تتم مشاركة معلومات مع هذا الحساب",
      "A Personal User must connect with you and explicitly enable sharing before any of their updates can appear here. This demonstration has no connected accounts.": "يجب أن يربط المستخدم الشخصي حسابه بك ويفعّل المشاركة صراحةً قبل ظهور أي تحديث. لا توجد حسابات مرتبطة في هذا العرض التجريبي.",
      "The dashboard's optional sample trend is illustrative only and is not member data.": "الاتجاه النموذجي الاختياري في لوحة العائلة للتوضيح فقط ولا يمثل بيانات عضو.",
      "No shared account is connected": "لا يوجد حساب مشترك مرتبط", "None": "لا شيء", "None available": "لا شيء متاح",
      "Latest mood summary": "ملخص المزاج الأخير", "Daily self-care completion count": "عدد أنشطة العناية اليومية المكتملة",
      "Latest mood check-in shared: {mood}": "آخر مزاج تمت مشاركته: {mood}",
      "Daily self-care check-ins completed: {done} of {total}": "أنشطة العناية اليومية المكتملة: {done} من {total}",
      "Updated {date}": "آخر تحديث: {date}", "{count} shared update": "تحديث مشترك واحد", "{count} shared updates": "{count} تحديثات مشتركة"
    },
    guidance: {
      "Nafas Family Guidance ? Demo": "إرشاد الأسرة من نفَس · تجريبي",
      "That sounds like a lot to manage. Thank you for telling me. I may not know exactly how it feels, but I want to understand.": "يبدو أن التعامل مع هذا صعب. شكرًا لأنك أخبرتني. قد لا أعرف تمامًا ما تشعر به، لكنني أريد أن أفهم.",
      "?What has felt hardest lately?? ?What helps you feel a little more supported?? Let them decide how much to share.": "«ما أصعب ما مررت به مؤخرًا؟» «ما الذي يجعلك تشعر بدعم أكبر؟» دعه يقرر مقدار ما يريد مشاركته.",
      "?That sounds like a lot to manage.? ?Thank you for telling me.? ?I may not know exactly how it feels, but I want to understand.?": "«يبدو أن التعامل مع هذا صعب.» «شكرًا لأنك أخبرتني.» «قد لا أعرف تمامًا ما تشعر به، لكنني أريد أن أفهم.»",
      "Connected person: None · Shared categories: None available · Last update: Not available": "الشخص المرتبط: لا يوجد · فئات المشاركة: لا شيء متاح · آخر تحديث: غير متاح",
      "Connected person: None · Shared categories: None available · Last update: Not available; no shared account is connected": "الشخص المرتبط: لا يوجد · فئات المشاركة: لا شيء متاح · آخر تحديث: غير متاح؛ لا يوجد حساب مشترك مرتبط",
      "Demo preview for {therapist} ? {topic}.{when}{time} Nothing was sent, booked, or saved.": "معاينة تجريبية لـ {therapist} · {topic}.{when}{time} لم يُرسل الطلب أو يُحجز موعد أو تُحفظ معلومات.",
      "{count} shared update": "تحديث مشترك واحد", "{count} shared updates": "{count} تحديثات مشتركة",
      "Updated {date}": "آخر تحديث: {date}",
      "Browser storage is unavailable; the demo request was not recorded.": "تخزين المتصفح غير متاح؛ لم يُسجّل الطلب التجريبي.",
      "Sign in with a Family demo account to send a request.": "سجّل الدخول بحساب عائلة تجريبي لإرسال طلب.",
      "Choose the Personal User's account email, not your Family account.": "أدخل البريد الإلكتروني لحساب المستخدم الشخصي، وليس حساب العائلة.",
      "Demo request recorded in this browser. No notification was sent. The Personal User must accept and select permissions.": "سُجّل الطلب التجريبي في هذا المتصفح. لم يُرسل أي إشعار. يجب أن يقبل المستخدم الشخصي الطلب ويحدد الأذونات.",
      "Nafas is not an emergency service. This portal does not monitor messages or send alerts.": "نفَس ليست خدمة طوارئ. لا تراقب هذه البوابة الرسائل ولا ترسل تنبيهات.",
      "You": "أنت",
      "If someone may be in immediate danger or cannot stay safe, contact your local emergency services now or go to the nearest emergency department. If it is safe for you, stay nearby and involve a trusted person. This demo chat cannot assess danger, monitor anyone, or contact help.": "إذا كان شخص ما في خطر فوري أو لا يستطيع الحفاظ على سلامته، فاتصل الآن بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ. إذا كان ذلك آمنًا، ابقَ قريبًا منه وأشرك شخصًا موثوقًا. لا يستطيع هذا الحوار التجريبي تقييم الخطر أو مراقبة أي شخص أو الاتصال بالمساعدة.",
      "Start by listening and acknowledging that things feel difficult. Ask what would help most right now: quiet company, help with one practical task, or space. Offer a small choice and respect their answer. If distress continues, encourage support from a qualified professional.": "ابدأ بالاستماع والإقرار بصعوبة ما يمر به. اسأله عمّا قد يفيده الآن: وجود هادئ، أو مساعدة في مهمة عملية، أو بعض المساحة. اعرض خيارًا بسيطًا واحترم إجابته. إذا استمر الضيق، شجّعه على طلب دعم مختص مؤهل.",
      "Try an open question such as, ?Would you like to tell me more?? Give them time, reflect what you heard, and ask whether they want listening or help thinking through options. Avoid comparisons, assumptions, and quick fixes.": "جرّب سؤالًا مفتوحًا مثل «هل تود أن تخبرني بالمزيد؟». امنحه وقتًا، وأعد صياغة ما سمعته، واسأله إن كان يريد منك الاستماع أو التفكير معه في الخيارات. تجنّب المقارنة والافتراض والحلول السريعة.",
      "You could say, ?You deserve support, and I can help you look at options if you want.? Ask permission before offering suggestions, let them choose a qualified provider, and offer practical help such as accompanying them. Their decision and privacy remain theirs.": "يمكنك أن تقول: «أنت تستحق الدعم ويمكنني مساعدتك في استكشاف الخيارات إذا رغبت». استأذن قبل تقديم الاقتراحات، ودعه يختار المختص المؤهل، واعرض مساعدة عملية كمرافقته. يبقى القرار والخصوصية له.",
      "Choose support you can offer sustainably, set clear limits on your time, and keep space for rest and your own relationships. Consider talking with someone you trust or a qualified professional for support for yourself too.": "اختر دعمًا تستطيع تقديمه باستدامة، وضع حدودًا واضحة لوقتك، واترك مساحة للراحة والعلاقات الخاصة بك. فكّر في التحدث مع شخص تثق به أو مختص مؤهل للحصول على دعم لنفسك أيضًا.",
      "You might begin with a calm, open question and ask what kind of support would feel useful. Offer one specific option, respect their boundaries, and avoid trying to diagnose or solve everything at once. A qualified mental health professional can help with ongoing concerns.": "يمكنك البدء بسؤال هادئ ومفتوح عمّا قد يكون مفيدًا من الدعم. اعرض خيارًا محددًا، واحترم حدوده، وتجنّب محاولة التشخيص أو حل كل شيء دفعة واحدة. يمكن لمختص صحة نفسية مؤهل المساعدة في معالجة المخاوف المستمرة.",
      "Try an open question such as, ?What has been weighing on you lately?? Then give them time to answer without rushing to fix it.": "جرّب سؤالًا مفتوحًا مثل «ما الذي يشغلك مؤخرًا؟» ثم امنحه وقتًا للإجابة دون التسرّع في حل الأمر.",
      "Offer one specific choice: ?Would help with a meal, a ride, or company be useful this week?? Let them choose or decline.": "اعرض خيارًا محددًا: «هل تفيدك مساعدة في وجبة أو توصيلة أو رفقة هذا الأسبوع؟» ودعه يختار أو يرفض.",
      "Ask what they are comfortable sharing and respect their answer. You can offer support without requesting access to private journals or conversations.": "اسأل عمّا يشعر بالارتياح لمشاركته واحترم إجابته. يمكنك تقديم الدعم دون طلب الاطلاع على يومياته أو محادثاته الخاصة.",
      "LEARN & SUPPORT": "تعلّم وادعم", "Support & Guidance": "الدعم والإرشاد", "Practical ideas for offering care while respecting your loved one's choices and boundaries.": "أفكار عملية لتقديم الدعم مع احترام خيارات من تحب وحدوده.",
      "FAMILY GUIDANCE · DEMO MODE": "إرشاد الأسرة · وضع تجريبي", "Ask for supportive ideas": "اسأل عن أفكار داعمة", "Start a new conversation": "ابدأ محادثة جديدة",
      "Explore general ideas for supporting someone you care about. This Family guidance chat is separate from the Personal User's private AI Support.": "استكشف أفكارًا عامة لدعم شخص تهتم لأمره. هذه المحادثة منفصلة عن دعم الذكاء الاصطناعي الخاص بالمستخدم الشخصي.",
      "How can I support someone who feels overwhelmed?": "كيف أدعم شخصًا يشعر بالإرهاق؟", "How can I listen without judging?": "كيف أستمع دون إصدار أحكام؟",
      "How can I encourage someone to seek professional help?": "كيف أشجّع شخصًا على طلب مساعدة مختصة؟", "How can I take care of my own wellbeing while supporting someone?": "كيف أعتني بعافيتي أثناء دعم شخص ما؟",
      "Nafas Family Guidance · Demo": "إرشاد الأسرة من نفَس · تجريبي", "Hi. I can offer general educational ideas for supporting a loved one. What would you like to explore?": "مرحبًا. يمكنني تقديم أفكار تثقيفية عامة لدعم شخص عزيز عليك. ما الموضوع الذي تود استكشافه؟",
      "Preparing a guidance response…": "جارٍ إعداد رد إرشادي…", "That response could not be prepared. Please try again.": "تعذّر إعداد الرد. حاول مرة أخرى.",
      "Your question": "سؤالك", "Send": "إرسال", "Demo responses are predefined educational guidance. No AI service is connected, and messages are not sent or saved.": "الردود التجريبية إرشادات تعليمية معدّة مسبقًا. لا توجد خدمة ذكاء اصطناعي متصلة، ولا تُرسل الرسائل أو تُحفظ.",
      "This assistant does not diagnose or provide therapy. It cannot monitor safety or contact anyone. If someone may be in immediate danger, contact your local emergency services or go to the nearest emergency department.": "لا يشخّص هذا المساعد ولا يقدّم علاجًا. ولا يراقب السلامة أو يتصل بأحد. إذا كان شخص ما في خطر فوري، فاتصل بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ.",
      "Listen with care": "استمع باهتمام", "Give them time to speak. Ask open questions, listen without judgment, and let them set the pace.": "امنحه وقتًا للحديث. اطرح أسئلة مفتوحة واستمع دون أحكام واترك له تحديد وتيرة الحديث.",
      "Would you like me to listen, or think through options with you?": "هل تفضّل أن أستمع إليك أم نفكر معًا في الخيارات؟",
      "Offer practical help": "قدّم مساعدة عملية", "Ask what would make today a little easier. Small, specific offers can be easier to accept than broad promises.": "اسأل عمّا قد يجعل اليوم أسهل قليلًا. قد يكون قبول المساعدة الصغيرة والمحددة أسهل من الوعود العامة.",
      "Would it help if I went with you to look for support?": "هل يفيدك أن أرافقك للبحث عن الدعم؟",
      "Respect privacy and choice": "احترم الخصوصية والاختيار", "Let your loved one decide what to share and with whom. Do not ask for access to their private journal or AI conversations.": "دع من تحب يقرر ما يشاركه ومع من. لا تطلب الاطلاع على يومياته الخاصة أو محادثاته مع الذكاء الاصطناعي.",
      "You can share only what feels comfortable.": "يمكنك مشاركة ما تشعر بالارتياح لمشاركته فقط.", "Look after yourself": "اعتنِ بنفسك",
      "Supporting someone can affect you too. Keep your own support network and make room for rest and boundaries.": "قد يؤثر دعم شخص ما فيك أيضًا. حافظ على شبكة دعمك واترك مساحة للراحة والحدود.", "You can care deeply and still take time for yourself.": "يمكنك الاهتمام كثيرًا بالآخرين وتخصيص وقت لنفسك أيضًا.",
      "EDUCATIONAL RESOURCES": "موارد تثقيفية", "Explore practical guidance": "استكشف إرشادات عملية", "All topics": "كل الموضوعات", "Emotional wellbeing": "العافية النفسية", "Communication": "التواصل", "Daily support": "الدعم اليومي", "Caregiver wellbeing": "عافية مقدّم الدعم",
      "EMOTIONAL WELLBEING": "العافية النفسية", "Notice without diagnosing": "لاحظ دون تشخيص", "People respond to stress in different ways. Ask what they have noticed and what support they want; avoid labeling or trying to diagnose them.": "يتفاعل الناس مع الضغط بطرق مختلفة. اسأل عمّا لاحظوه ونوع الدعم الذي يريدونه، وتجنّب التصنيف أو محاولة التشخيص.", "Read supportive questions": "اقرأ أسئلة داعمة",
      "What has felt hardest lately? What helps you feel a little more supported? Let them decide how much to share.": "ما أصعب ما مررت به مؤخرًا؟ ما الذي يجعلك تشعر بدعم أكبر؟ دعه يقرر مقدار ما يريد مشاركته.",
      "Acknowledge their feelings": "اعترف بمشاعرهم", "Reflect what you hear without comparing, dismissing, or immediately trying to fix the feeling.": "أعد صياغة ما تسمعه دون مقارنة أو تقليل من مشاعر الشخص أو محاولة حلها فورًا.", "Read example responses": "اقرأ أمثلة للردود",
      "That sounds like a lot to manage. Thank you for telling me. I may not know exactly how it feels, but I want to understand.": "يبدو أن التعامل مع هذا صعب. شكرًا لأنك أخبرتني. قد لا أعرف تمامًا ما تشعر به، لكنني أريد أن أفهم.",
      "Offer specific, small help": "قدّم مساعدة بسيطة ومحددة", "Everyday tasks can feel more manageable when support is practical and offered with permission.": "قد تصبح المهام اليومية أسهل عندما تكون المساعدة عملية وتُعرض بعد الاستئذان.", "Read practical ideas": "اقرأ أفكارًا عملية",
      "Ask whether help with a meal, a ride, an errand, or company would be useful. Accept no and ask again another time if appropriate.": "اسأل إن كانت المساعدة بوجبة أو توصيلة أو مهمة أو مرافقة ستفيده. تقبّل الرفض واسأل مرة أخرى لاحقًا إذا كان ذلك مناسبًا.",
      "CAREGIVER WELLBEING": "عافية مقدّم الدعم", "Keep supportive boundaries": "حافظ على حدود داعمة", "Choose realistic ways to help and make time for your own rest, relationships, and support.": "اختر طرقًا واقعية للمساعدة وخصص وقتًا لراحتك وعلاقاتك ودعمك الشخصي.", "Read self-care ideas": "اقرأ أفكارًا للعناية بالنفس",
      "Decide when you are available, identify someone you can talk with, and seek your own professional support if the situation is weighing on you.": "حدّد أوقات تفرغك، واختر شخصًا يمكنك التحدث معه، واطلب دعمًا مهنيًا لنفسك إذا كان الموقف يثقل عليك.",
      "General educational information only. It does not replace advice from a qualified professional.": "معلومات تثقيفية عامة فقط، ولا تغني عن مشورة مختص مؤهل.", "GUIDED PROMPT · NOT AI": "سؤال إرشادي · ليس ذكاءً اصطناعيًا", "Choose a conversation prompt": "اختر سؤالًا للمحادثة", "What would you like help with?": "في أي موضوع تود المساعدة؟", "Choose a topic": "اختر موضوعًا", "Starting a supportive conversation": "بدء محادثة داعمة", "Offering practical help": "تقديم مساعدة عملية", "Respecting boundaries": "احترام الحدود", "Show suggestion": "عرض اقتراح", "Suggestions are predefined educational text. No AI service is connected.": "الاقتراحات نصوص تعليمية معدّة مسبقًا. لا توجد خدمة ذكاء اصطناعي متصلة."
    },
    consultations: {
      "Family Consultations": "استشارات الأسرة",
      "Request an individual consultation with an approved therapist. A subscription is not required.": "اطلب استشارة فردية من معالج معتمد. لا يلزم اشتراك.",
      "PROVIDER AVAILABILITY": "توفر المختصين",
      "Consultation requests": "طلبات الاستشارة",
      "Family consultation submission is temporarily unavailable because NafasDB has no approved therapist consultation pricing. No request or payment will be created.": "إرسال طلب الاستشارة العائلية غير متاح مؤقتًا لعدم وجود أسعار استشارات معتمدة للمعالجين في NafasDB. لن يتم إنشاء طلب أو تحصيل دفعة.",
      "Request type": "نوع الطلب", "For myself": "لنفسي",
      "For a connected Personal User": "لمستخدم شخصي مرتبط",
      "Connected Personal User": "المستخدم الشخصي المرتبط",
      "Select a connected person": "اختر شخصًا مرتبطًا",
      "Consultation topic": "موضوع الاستشارة", "Format": "الصيغة",
      "Preferred date and time (Jordan local time)": "التاريخ والوقت المفضلان (بتوقيت الأردن)",
      "Preferred date": "التاريخ المفضل", "Jordan local time": "بتوقيت الأردن",
      "Additional details": "تفاصيل إضافية", "Request submission unavailable": "إرسال الطلب غير متاح",
      "Consultation history": "سجل الاستشارات", "No consultation requests have been submitted.": "لم يتم إرسال طلبات استشارة.",
      "Beneficiary": "المستفيد", "Status": "الحالة",
      "You": "أنت", "Pending": "قيد الانتظار", "Accepted": "مقبول", "Declined": "مرفوض", "Withdrawn": "مسحوب",
      "Online": "عبر الإنترنت", "In person": "حضوري",
      "Supporting a Loved One": "دعم أحد أفراد الأسرة", "Understanding Depression": "فهم الاكتئاب",
      "Family Communication": "التواصل الأسري", "Caregiver Wellbeing": "عافية مقدم الرعاية",
      "General Consultation": "استشارة عامة",
      "Family consultation guidance": "إرشادات استشارات الأسرة",
      "A family consultation may help you discuss supportive communication, practical boundaries, and ways to care for yourself. It does not provide access to a Personal User's private records.": "قد تساعدك استشارة الأسرة على مناقشة التواصل الداعم والحدود العملية وطرق العناية بنفسك. ولا تتيح الاطلاع على السجلات الخاصة للمستخدم الشخصي.",
      "Therapist consultation requests are unavailable until an approved provider and price are available.": "طلبات استشارة المعالج غير متاحة إلى حين توفر مختص وسعر معتمدين.",
      "Review the consultation details and try again.": "راجع تفاصيل الاستشارة ثم حاول مجددًا.",
      "Certificates: {certificates}": "الشهادات: {certificates}",
      "Preferred date: {date}.": "التاريخ المفضل: {date}.", "No date selected.": "لم يتم اختيار تاريخ.",
      "Preferred time: {time}.": "الوقت المفضل: {time}.", "No time selected.": "لم يتم اختيار وقت.",
      "PROFESSIONAL SUPPORT": "دعم مهني", "Consultations": "الاستشارات", "Explore the sample therapist information already available in Nafas.": "استكشف معلومات المعالجين النموذجية المتاحة في نفَس.",
      "Clinical Psychologist · Sample profile": "أخصائية نفسية إكلينيكية · ملف نموذجي", "Therapist · Sample profile": "معالج نفسي · ملف نموذجي", "Counselor · Sample profile": "مرشد نفسي · ملف نموذجي",
      "Stress management, anxiety, and life transitions.": "إدارة الضغط والقلق والتحولات الحياتية.", "Relationships, confidence, and emotional wellbeing.": "العلاقات والثقة والعافية العاطفية.", "Emotional awareness and personal development.": "الوعي العاطفي والتطور الشخصي.",
      "These are sample profiles from the existing Nafas session page. No provider availability or credentials are verified by this demo.": "هذه ملفات نموذجية من صفحة الجلسات في نفَس. لا يتحقق هذا العرض التجريبي من توفر المعالجين أو مؤهلاتهم.",
      "DEMO ONLY": "تجريبي فقط", "Prepare a consultation request": "جهّز طلب استشارة", "This form is for preview only. It does not contact a therapist, create an appointment, or save your information.": "هذا النموذج للمعاينة فقط. لا يتصل بمعالج ولا ينشئ موعدًا ولا يحفظ معلوماتك.",
      "Sample therapist": "معالج نموذجي", "Choose a sample profile": "اختر ملفًا نموذجيًا", "Consultation topic": "موضوع الاستشارة", "General wellbeing support": "دعم عام للعافية", "Supporting a family member": "دعم أحد أفراد الأسرة", "Understanding available services": "التعرّف على الخدمات المتاحة",
      "Preferred date": "التاريخ المفضل", "Preferred time": "الوقت المفضل", "Optional": "اختياري", "Optional message": "رسالة اختيارية", "Share only information about your own request. Do not include another person's private clinical details.": "شارك معلومات عن طلبك فقط. لا تذكر تفاصيل سريرية خاصة بشخص آخر.",
      "Preview demo request": "معاينة طلب تجريبي", "WHAT TO EXPECT": "ما المتوقع", "Family consultation guidance": "إرشادات استشارات الأسرة", "A family consultation may help you discuss supportive communication, practical boundaries, and ways to care for yourself. It should not expose a Personal User's private information without their permission.": "قد تساعدك استشارة الأسرة على مناقشة التواصل الداعم والحدود العملية وطرق العناية بنفسك. ويجب ألا تكشف معلومات المستخدم الشخصي الخاصة دون إذنه.",
      "This prototype has no verified provider availability or booking service. For real care, contact a qualified professional through a service you can verify.": "لا يتضمن هذا النموذج توفرًا مؤكدًا للمعالجين أو خدمة حجز. للحصول على رعاية فعلية، تواصل مع مختص مؤهل عبر جهة يمكنك التحقق منها.",
      "Demo preview for {therapist} · {topic}.{when}{time} Nothing was sent, booked, or saved.": "معاينة تجريبية لـ {therapist} · {topic}.{when}{time} لم يُرسل الطلب أو يُحجز موعد أو تُحفظ معلومات.",
      " Preferred date: {date}.": " التاريخ المفضل: {date}.", " No date selected.": " لم يتم اختيار تاريخ.",
      " Preferred time: {time}.": " الوقت المفضل: {time}.", " No time selected.": " لم يتم اختيار وقت."
    },
    safety: {
      "SUPPORT & SAFETY": "الدعم والسلامة", "Help & Safety": "المساعدة والسلامة", "Guidance for getting support and responding when someone may be at risk.": "إرشادات للحصول على الدعم والتصرف عندما يكون شخص ما معرضًا للخطر.",
      "IMMEDIATE DANGER": "خطر فوري", "Contact local emergency help.": "اتصل بخدمات الطوارئ المحلية.",
      "If you believe someone may act on thoughts of harming themselves or another person, contact your local emergency services or go to the nearest emergency department. If it is safe, stay with them and involve a trusted person nearby.": "إذا اعتقدت أن شخصًا قد يؤذي نفسه أو شخصًا آخر، فاتصل بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ. إذا كان ذلك آمنًا، ابقَ معه وأشرك شخصًا موثوقًا قريبًا.",
      "Nafas is not an emergency service. This portal does not monitor messages or send alerts.": "نفَس ليست خدمة طوارئ. لا تراقب هذه البوابة الرسائل ولا ترسل تنبيهات.", "Talk and listen": "تحدث واستمع", "Ask calmly and directly how they are doing. Listen without judgment and take what they tell you seriously.": "اسأل بهدوء ووضوح عن حاله. استمع دون أحكام وخذ كلامه بجدية.",
      "Stay connected": "ابقَ على تواصل", "Ask what would help right now. Encourage support from a qualified professional or someone they trust.": "اسأل عمّا قد يساعده الآن. شجّعه على طلب دعم مختص مؤهل أو شخص يثق به.",
      "Find local support": "ابحث عن دعم محلي", "Emergency numbers and crisis resources vary by location. Contact local health services or emergency responders for guidance in your area.": "تختلف أرقام الطوارئ وموارد الأزمات حسب المكان. تواصل مع الخدمات الصحية المحلية أو فرق الطوارئ لمعرفة الإرشادات في منطقتك.",
      "USEFUL NEXT STEPS": "خطوات تالية مفيدة", "Continue to the right support": "تابع إلى الدعم المناسب", "Read practical, respectful suggestions.": "اقرأ اقتراحات عملية ومحترمة.", "Explore sample consultation options.": "استكشف خيارات استشارات نموذجية.", "Review the current connection and consent state.": "راجع حالة الاتصال والموافقة الحالية.",
      "Family Portal · Frontend demo": "بوابة العائلة · عرض واجهة تجريبي"
    },
    profile: {
      "YOUR FAMILY ACCOUNT": "حساب العائلة", "My Profile & Settings": "ملفي الشخصي والإعدادات", "These controls demonstrate the Family Portal layout. Your account information is not connected or stored.": "توضح هذه الأدوات شكل بوابة العائلة. معلومات حسابك غير مرتبطة بخدمة ولا يتم حفظها.",
      "PROFILE": "الملف الشخصي", "Family account details": "تفاصيل حساب العائلة", "Display name": "الاسم المعروض", "Email address": "البريد الإلكتروني", "Portal notifications": "إشعارات البوابة", "Preview notification preference (demo only)": "معاينة تفضيل الإشعارات (تجريبي فقط)", "Save profile": "حفظ الملف الشخصي", "Your display name and language preference are saved to your Nafas account. Email address changes are not available here.": "يُحفظ الاسم الظاهر وتفضيل اللغة في حسابك على نفَس. لا يمكن تغيير البريد الإلكتروني من هنا.", "Profile updated successfully.": "تم تحديث الملف الشخصي بنجاح.", "Display name is required.": "الاسم الظاهر مطلوب.", "Display name must be between 2 and 80 characters.": "يجب أن يتراوح الاسم الظاهر بين حرفين و80 حرفًا.",
      "Preview complete. Profile details were not saved, and no notification was sent.": "اكتملت المعاينة. لم تُحفظ تفاصيل الملف الشخصي ولم يُرسل أي إشعار.",
      "Your profile preview has unsaved changes. Return to role selection and discard this page's entries?": "تحتوي معاينة ملفك على تغييرات غير محفوظة. هل تريد العودة إلى اختيار الدور وتجاهل المدخلات؟"
    },
    practice: {
      "BUILD SUPPORTIVE SKILLS": "طوّر مهارات الدعم", "Interactive examples for preparing respectful, supportive conversations.": "أمثلة تفاعلية للاستعداد لمحادثات داعمة ومحترمة.",
      "CHOOSE A SCENARIO": "اختر سيناريو", "Choose a scenario": "اختر سيناريو", "Read the situation, choose a response, and explore the feedback.": "اقرأ الموقف واختر ردًا ثم اطّلع على الملاحظات التثقيفية.",
      "Choose scenario": "اختيار سيناريو", "Situation": "الموقف", "Choose your response": "اختر ردك", "Educational feedback": "ملاحظات تثقيفية",
      "Try another response": "جرّب ردًا آخر", "Retry this scenario": "أعد هذا السيناريو", "Continue to next scenario": "تابع إلى السيناريو التالي", "Back to scenarios": "العودة إلى السيناريوهات", "Completed": "مكتمل", "Not completed": "غير مكتمل",
      "Progress is stored in this browser only. This practice does not assess clinical skills.": "يُحفظ التقدم في هذا المتصفح فقط. لا يقيّم هذا التدريب المهارات السريرية.",
      "If someone may be in immediate danger, contact local emergency services or go to the nearest emergency department. Nafas does not monitor or contact anyone.": "إذا كان شخص ما في خطر فوري، فاتصل بخدمات الطوارئ المحلية أو توجّه إلى أقرب قسم طوارئ. لا تراقب نفَس الأشخاص ولا تتصل بأحد نيابةً عنهم.",
      "Scenario {number} of {total}": "السيناريو {number} من {total}", "Your progress: {done} of {total}": "تقدمك: {done} من {total}"
    }
    ,phaseTwo: {
      "Changes in mood, sleep, connection with others, daily routines, or expressions of hopelessness may be reasons to check in with care. A sign alone does not establish a diagnosis or predict what someone will do.": "قد تكون التغيّرات في المزاج أو النوم أو التواصل مع الآخرين أو الروتين اليومي أو التعبير عن اليأس سبباً للاطمئنان بلطف. ولا تكفي علامة واحدة للتشخيص أو للتنبؤ بتصرف شخص ما.", "Ask calmly and directly what is happening and whether they feel safe right now.": "اسأل بهدوء ووضوح عمّا يحدث وما إذا كان يشعر بالأمان الآن.", "Listen without judgment; do not promise secrecy if immediate safety is at stake.": "استمع دون أحكام، ولا تعد بالسرية إذا كانت السلامة الفورية على المحك.", "Offer to stay nearby when safe and help them reach a trusted person or qualified professional.": "اعرض البقاء بالقرب منه إذا كان ذلك آمناً، وساعده في الوصول إلى شخص موثوق أو مختص مؤهل.", "Emergency numbers and crisis resources vary by location. Contact local health services or emergency responders for verified guidance in your area. Nafas does not provide unverified numbers.": "تختلف أرقام الطوارئ وموارد الأزمات حسب الموقع. تواصل مع الخدمات الصحية المحلية أو الطوارئ للحصول على إرشادات موثوقة في منطقتك. لا تعرض نفَس أرقاماً غير متحقق منها.", "Write what you might say. Your text is not analyzed; you will receive general educational guidance.": "اكتب ما قد تقوله. لن يُحلل النص؛ وستحصل على إرشاد تعليمي عام."
    },
    phaseTwoLabels: {
      "My Connections": "اتصالاتي", "Manage invitations and permissions": "إدارة الدعوات والأذونات", "Connected Accounts": "الحسابات المرتبطة", "Language and display": "اللغة والعرض", "Use the AR / EN control in the page header to change language. Your choice is saved for this browser.": "استخدم زر AR / EN في أعلى الصفحة لتغيير اللغة. يُحفظ اختيارك في هذا المتصفح.", "Arabic pages use right-to-left direction; English pages use left-to-right direction.": "تستخدم الصفحات العربية اتجاه الكتابة من اليمين إلى اليسار، والإنجليزية من اليسار إلى اليمين.", "Privacy and security controls": "إعدادات الخصوصية والأمان", "Review connection permissions": "مراجعة أذونات الاتصال", "No connected accounts or invitations yet.": "لا توجد حسابات مرتبطة أو دعوات بعد.", "Recognize changes without trying to diagnose": "لاحظ التغيّرات دون محاولة التشخيص", "Listen, ask, and connect to support": "استمع واسأل وساعد في الوصول إلى الدعم", "Emergency Resources": "موارد الطوارئ", "Related learning path: {label}": "مسار تعلّم مقترح: {label}", "Understanding Depression": "فهم الاكتئاب", "Understanding Anxiety": "فهم القلق", "Communication & Active Listening": "التواصل والاستماع الفعّال", "Providing Emotional Support": "تقديم الدعم العاطفي", "Self-Care for Supporters": "العناية الذاتية لمقدّمي الدعم", "Crisis Awareness": "التوعية بالأزمات", "Open in the Academy": "افتح في الأكاديمية", "Free practice": "تدريب حر", "Show learning guidance": "اعرض إرشاداً تعليمياً", "Start with listening and care.": "ابدأ بالاستماع والاهتمام."
    }
  };

  const dictionary = Object.assign({}, ...Object.values(resources));
  Object.assign(dictionary, {
    "Learning & Practice":"التعلّم والتدريب", "Caregiver Wellbeing":"العناية بمقدم الدعم",
    "My Profile":"ملفي الشخصي", "Account Settings":"إعدادات الحساب",
    "Privacy & Permissions":"الخصوصية والأذونات", "Notification Settings":"إعدادات الإشعارات",
    "Sign Out":"تسجيل الخروج", "Sign out":"تسجيل الخروج", "Account menu":"قائمة الحساب",
    "Breadcrumb":"مسار التنقل", "Recent notifications":"الإشعارات الأخيرة",
    "My Connections":"روابطي", "View details":"عرض التفاصيل",
    "Private Personal User content is not available here. Review sharing permissions in My Loved Ones. Only the connected Personal User can change their sharing permissions.":"لا يتوفر هنا المحتوى الخاص بالمستخدم الشخصي. راجع أذونات المشاركة في أحبائي. يمكن للمستخدم الشخصي المرتبط وحده تغيير أذونات مشاركته.",
    "Manage your Family account preferences and free support services.":"أدر تفضيلات حساب العائلة وخدمات الدعم المجانية.",
    "Subject":"الموضوع", "Category":"الفئة", "Description":"الوصف", "Submit":"إرسال",
    "My support requests":"طلبات الدعم الخاصة بي", "Request saved":"تم حفظ الطلب",
    "Request unavailable or already submitted":"الطلب غير متاح أو مكرر",
    "General Assistance":"مساعدة عامة", "Account Issues":"مشكلات الحساب",
    "Subscription Issues":"مشكلات الاشتراك", "Session Issues":"مشكلات الجلسات",
    "Technical Problems":"مشكلات تقنية", "Privacy Requests":"طلبات الخصوصية"
  });
  Object.assign(dictionary, {
  "Therapist directory": "دليل الأخصائيين",
  "No eligible therapists are currently listed.": "لا يوجد أخصائيون مؤهلون منشورون حاليًا.",
  "Consultation history": "سجل الاستشارات",
  "No consultation requests have been submitted.": "لم تُرسل أي طلبات استشارة بعد.",
  "Scheduled sessions": "الجلسات المجدولة",
  "No scheduled sessions available.": "لا توجد جلسات مجدولة متاحة.",
  "Consultation requests": "طلبات الاستشارة",
  "No consultation requests available.": "لا توجد طلبات استشارة متاحة.",
  "Sessions": "الجلسات",
  "Consultation topic": "موضوع الاستشارة",
  "Additional details": "تفاصيل إضافية",
  "Format": "الطريقة",
  "Online": "عن بُعد",
  "In person": "حضوري",
  "Preferred date and time (Jordan)": "التاريخ والوقت المفضلان (الأردن)",
  "Submit consultation request": "إرسال طلب الاستشارة",
  "Beneficiary": "المستفيد",
  "For myself": "لنفسي",
  "Approve": "موافقة",
  "Reject": "رفض",
  "Revoke consent": "سحب الموافقة",
  "Accept request": "قبول الطلب",
  "Decline request": "رفض الطلب",
  "Not currently available for requests.": "غير متاح لاستقبال الطلبات حاليًا.",
  "A Family price is not available for self-consultation.": "لا يتوفر سعر عائلي للاستشارة الشخصية لفرد العائلة.",
  "Requests for a connected Personal User use the Individual price and require their consent.": "تستخدم طلبات المستخدم الشخصي المرتبط السعر الفردي وتتطلب موافقته.",
  "Consultation request submitted.": "تم إرسال طلب الاستشارة.",
  "Review the consultation details.": "راجع تفاصيل الاستشارة.",
  "Consultation unavailable.": "الاستشارة غير متاحة.",
  "Consultation permission is required.": "يلزم إذن مشاركة الاستشارات.",
  "An approved price is required.": "يلزم سعر معتمد.",
  "Consultation decision recorded.": "تم تسجيل قرار الاستشارة.",
  "This request cannot be reviewed.": "لا يمكن مراجعة هذا الطلب.",
  "Pending": "قيد الانتظار",
  "Accepted": "مقبول",
  "Declined": "مرفوض",
  "Approved": "معتمد",
  "Rejected": "مرفوض",
  "Revoked": "مسحوب",
  "Scheduled": "مجدول",
  "Completed": "مكتمل",
  "Cancelled": "ملغى",
  "Select a client to view their details.": "اختر مستخدمًا لعرض تفاصيله.",
  "Only authorized care information is available.": "تتوفر معلومات الرعاية المصرح بها فقط.",
  "No active care relationships available.": "لا توجد علاقات رعاية نشطة.",
  "ConsultationsRequests": "طلبات الاستشارة",
  "ClientDetails": "تفاصيل المستخدم",
  "MyClients": "المستخدمون المرتبطون",
  "SessionsConsultations": "الجلسات والاستشارات",
  "Consent": "الموافقة",
  "Preferred time": "الوقت المفضل"
  ,"A consultation request needs your consent.": "يتطلب طلب استشارة موافقتك."
  ,"A new consultation request is available.": "يتوفر طلب استشارة جديد."
  ,"Consultation consent was updated.": "تم تحديث موافقة الاستشارة."
  ,"The therapist updated a consultation request.": "حدّث الأخصائي طلب استشارة."
  ,"A consultation request was updated.": "تم تحديث طلب استشارة."
  ,"Payment and scheduling are not available yet. No appointment is confirmed.": "الدفع والجدولة غير متاحين بعد. لم يتم تأكيد أي موعد."
  ,"Select a beneficiary": "اختر المستفيد"
});
  Object.assign(dictionary, {
    "Send a Little Support": "أرسل رسالة دعم قصيرة",
    "Choose an approved message": "اختر رسالة معتمدة",
    "Choose a message": "اختر رسالة",
    "Send support": "إرسال رسالة دعم",
    "Your supportive message was sent.": "تم إرسال رسالة الدعم.",
    "You have reached the daily limit of three support messages for this connection.": "وصلت إلى الحد اليومي، وهو ثلاث رسائل دعم لهذا الاتصال.",
    "Choose one of the approved support messages.": "اختر إحدى رسائل الدعم المعتمدة.",
    "The message could not be sent right now. Please try again.": "تعذر إرسال الرسالة الآن. يُرجى المحاولة مجددًا.",
    "This connection is not currently allowed to receive support messages.": "لا يُسمح لهذا الاتصال حاليًا باستقبال رسائل الدعم.",
    " of 3 support messages remaining today (UTC).": " من 3 رسائل دعم متبقية اليوم (بتوقيت UTC).",
    "The daily limit of three messages for this connection has been reached.": "تم بلوغ الحد اليومي البالغ ثلاث رسائل لهذا الاتصال.",
    "I'm here for you.": "أنا هنا من أجلك.",
    "Take your time. There's no rush.": "خذ وقتك، لا داعي للاستعجال.",
    "Thinking of you today.": "أفكر بك اليوم.",
    "You're not alone.": "لست وحدك.",
    "I'm proud of you.": "أنا فخور بك.",
    "One step at a time.": "خطوة واحدة في كل مرة.",
    "Notification preferences": "تفضيلات الإشعارات",
    "In-app notification preferences": "تفضيلات إشعارات التطبيق",
    "Account, connection, permission, support, and required safety notifications remain enabled. Optional educational tips are off unless you choose to receive them.": "تبقى إشعارات الحساب والاتصال والأذونات والدعم والسلامة المطلوبة مفعّلة. تكون النصائح التثقيفية الاختيارية متوقفة ما لم تختر تلقيها.",
    "Operational, account, connection, permission, support and required safety notifications stay enabled. You can choose whether to receive optional educational tips.": "تبقى الإشعارات التشغيلية وإشعارات الحساب والاتصال والأذونات والدعم والسلامة المطلوبة مفعّلة. يمكنك اختيار تلقي النصائح التثقيفية الاختيارية.",
    "Receive optional educational tips": "تلقي النصائح التثقيفية الاختيارية",
    "Save notification preferences": "حفظ تفضيلات الإشعارات",
    "Notification preferences updated.": "تم تحديث تفضيلات الإشعارات.",
    "Recent notifications": "أحدث الإشعارات",
    "unread": "غير مقروء",
    "No notifications yet.": "لا توجد إشعارات بعد.",
    "Mark all as read": "تحديد الكل كمقروء",
    "Mark as read": "تحديد كمقروء",
    "A new connection request is waiting for you.": "لديك طلب اتصال جديد.",
    "A connection request was updated.": "تم تحديث طلب اتصال.",
    "A sharing permission was updated.": "تم تحديث إذن مشاركة.",
    "You received a supportive message.": "وصلتك رسالة دعم.",
    "Someone appreciated your support message.": "عبّر أحدهم عن تقديره لرسالة الدعم.",
    "A consultation request was updated.": "تم تحديث طلب استشارة.",
    "A subscription status was updated.": "تم تحديث حالة الاشتراك.",
    "There is a safety-related update for you.": "لديك تحديث متعلق بالسلامة.",
    "A new educational resource is available.": "يتوفر مورد تثقيفي جديد.",
    "You have a new Nafas update.": "لديك تحديث جديد من نفَس.",
    "Your support message was updated.": "تم تحديث رسالة الدعم.",
    "That support message is already updated.": "تم تحديث رسالة الدعم هذه مسبقًا.",
    "This support message could not be updated.": "تعذر تحديث رسالة الدعم هذه.",
    "Support message history": "سجل رسائل الدعم",
    "Mark as read": "تحديد كمقروء",
    "Send appreciation ♥": "إرسال تقدير ♥",
    "Appreciation sent": "تم إرسال التقدير",
    "Dismiss": "إخفاء",
    "Dismissed": "مخفاة",
    "Read": "مقروءة",
    "Unread": "غير مقروءة",
    "Notification preferences": "\u062a\u0641\u0636\u064a\u0644\u0627\u062a \u0627\u0644\u0625\u0634\u0639\u0627\u0631\u0627\u062a",
    "Enable portal notifications (demo only)": "\u062a\u0641\u0639\u064a\u0644 \u0625\u0634\u0639\u0627\u0631\u0627\u062a \u0627\u0644\u0628\u0648\u0627\u0628\u0629 (\u0646\u0645\u0648\u0630\u062c \u0641\u0642\u0637)",
    "Connection invitations": "\u062f\u0639\u0648\u0627\u062a \u0627\u0644\u0631\u0628\u0637",
    "Consultation updates": "\u062a\u062d\u062f\u064a\u062b\u0627\u062a \u0627\u0644\u0627\u0633\u062a\u0634\u0627\u0631\u0627\u062a",
    "Support message appreciation": "\u0627\u0644\u062a\u0642\u062f\u064a\u0631 \u0639\u0644\u0649 \u0631\u0633\u0627\u0626\u0644 \u0627\u0644\u062f\u0639\u0645",
    "Authorized safety notifications": "\u0625\u0634\u0639\u0627\u0631\u0627\u062a \u0627\u0644\u0633\u0644\u0627\u0645\u0629 \u0627\u0644\u0645\u0635\u0631\u062d \u0628\u0647\u0627",
    "Rate this completed consultation": "\u0642\u064a\u0651\u0645 \u0647\u0630\u0647 \u0627\u0644\u0627\u0633\u062a\u0634\u0627\u0631\u0629 \u0627\u0644\u0645\u0643\u062a\u0645\u0644\u0629",
    "Choose a rating": "\u0627\u062e\u062a\u0631 \u062a\u0642\u064a\u064a\u0645\u064b\u0627",
    "Optional comment (up to 500 characters)": "\u062a\u0639\u0644\u064a\u0642 \u0627\u062e\u062a\u064a\u0627\u0631\u064a (\u062d\u062a\u0649 500 \u062d\u0631\u0641)",
    "Submit review": "\u0625\u0631\u0633\u0627\u0644 \u0627\u0644\u062a\u0642\u064a\u064a\u0645",
    "Your demo review was saved.": "\u062d\u064f\u0641\u0638 \u062a\u0642\u064a\u064a\u0645\u0643 \u0627\u0644\u062a\u062c\u0631\u064a\u0628\u064a.",
    "Your choice is saved for this Family account.": "\u064a\u064f\u062d\u0641\u0638 \u0627\u062e\u062a\u064a\u0627\u0631\u0643 \u0644\u0647\u0630\u0627 \u0627\u0644\u062d\u0633\u0627\u0628 \u0627\u0644\u0639\u0627\u0626\u0644\u064a.",
    "Accept proposed reschedule": "\u0642\u0628\u0648\u0644 \u0627\u0644\u0645\u0648\u0639\u062f \u0627\u0644\u0628\u062f\u064a\u0644",
    "Decline proposed reschedule": "\u0631\u0641\u0636 \u0627\u0644\u0645\u0648\u0639\u062f \u0627\u0644\u0628\u062f\u064a\u0644",
    "Therapist proposed {date} at {time}. Your current confirmed time and payment remain unchanged until you accept.": "\u0627\u0642\u062a\u0631\u062d \u0627\u0644\u0645\u0639\u0627\u0644\u062c \u0645\u0648\u0639\u062f\u064b\u0627 \u0641\u064a {date} \u0639\u0646\u062f {time}. \u064a\u0628\u0642\u0649 \u0645\u0648\u0639\u062f\u0643 \u0627\u0644\u0645\u0624\u0643\u062f \u0627\u0644\u062d\u0627\u0644\u064a \u0648\u062f\u0641\u0639\u0643 \u062f\u0648\u0646 \u062a\u063a\u064a\u064a\u0631 \u062d\u062a\u0649 \u062a\u0648\u0627\u0641\u0642.",
    "The proposed time is no longer available. Your current booking and payment remain unchanged.": "\u0644\u0645 \u064a\u0639\u062f \u0627\u0644\u0645\u0648\u0639\u062f \u0627\u0644\u0645\u0642\u062a\u0631\u062d \u0645\u062a\u0627\u062d\u064b\u0627. \u0633\u064a\u0628\u0642\u0649 \u062d\u062c\u0632\u0643 \u0648\u062f\u0641\u0639\u0643 \u0627\u0644\u062d\u0627\u0644\u064a\u0627\u0646 \u062f\u0648\u0646 \u062a\u063a\u064a\u064a\u0631.",
    "The proposed time is no longer available. Ask the therapist for another time.": "\u0644\u0645 \u064a\u0639\u062f \u0627\u0644\u0645\u0648\u0639\u062f \u0627\u0644\u0645\u0642\u062a\u0631\u062d \u0645\u062a\u0627\u062d\u064b\u0627. \u0627\u0637\u0644\u0628 \u0645\u0648\u0639\u062f\u064b\u0627 \u0622\u062e\u0631 \u0645\u0646 \u0627\u0644\u0645\u0639\u0627\u0644\u062c.",
    "This appointment time is no longer available; contact the therapist for another time.": "\u0644\u0645 \u064a\u0639\u062f \u0645\u0648\u0639\u062f \u0627\u0644\u0627\u0633\u062a\u0634\u0627\u0631\u0629 \u0645\u062a\u0627\u062d\u064b\u0627. \u062a\u0648\u0627\u0635\u0644 \u0645\u0639 \u0627\u0644\u0645\u0639\u0627\u0644\u062c \u0644\u0627\u062e\u062a\u064a\u0627\u0631 \u0645\u0648\u0639\u062f \u0622\u062e\u0631.",
    "That appointment is outside availability or overlaps another Personal, Family, or Group session.": "\u0647\u0630\u0627 \u0627\u0644\u0645\u0648\u0639\u062f \u062e\u0627\u0631\u062c \u0627\u0644\u062a\u0648\u0641\u0631 \u0623\u0648 \u064a\u062a\u062f\u0627\u062e\u0644 \u0645\u0639 \u062c\u0644\u0633\u0629 \u0644\u0644\u0645\u0633\u062a\u062e\u062f\u0645 \u0627\u0644\u0634\u062e\u0635\u064a \u0623\u0648 \u0627\u0644\u0639\u0627\u0626\u0644\u0629 \u0623\u0648 \u0627\u0644\u0645\u062c\u0645\u0648\u0639\u0629."
  });
  Object.assign(dictionary, {
    "Mood summary sharing permission was granted.": "تم منح إذن مشاركة ملخص المزاج.",
    "Mood summary sharing permission was revoked.": "تم سحب إذن مشاركة ملخص المزاج.",
    "Activity summary sharing permission was granted.": "تم منح إذن مشاركة ملخص الأنشطة.",
    "Activity summary sharing permission was revoked.": "تم سحب إذن مشاركة ملخص الأنشطة.",
    "SHARING STATUS": "حالة المشاركة",
    "Shared summaries are not available yet": "الملخصات المشتركة غير متاحة بعد",
    "CONSENT-BASED UPDATES": "تحديثات قائمة على الموافقة",
    "Shared Wellness": "العافية المشتركة",
    "Permission management is available below. Shared summaries are not available yet.": "يمكنك مراجعة الأذونات أدناه. الملخصات المشتركة غير متاحة بعد.",
    "Consent and sharing settings": "إعدادات الموافقة والمشاركة",
    "No active connection permissions are available.": "لا توجد أذونات اتصال فعّالة متاحة.",
    "Permissions can be changed only by the connected Personal User. A grant does not itself make a feature available. Private journals and AI conversations are never shared with Family Members.": "لا يستطيع تغيير الأذونات إلا المستخدم الشخصي المرتبط. ولا يعني منح الإذن أن الميزة أصبحت متاحة. لا تُشارك اليوميات الخاصة أو محادثات الذكاء الاصطناعي مع أفراد العائلة.",
    "Mood Summary": "ملخص المزاج", "Activity Summary": "ملخص الأنشطة", "Support Messages": "رسائل الدعم", "Safety Alerts": "تنبيهات السلامة", "Consultation Requests": "طلبات الاستشارة",
    "Allow this Family Member to access a mood summary when an eligible Family subscription is active.": "السماح لفرد العائلة بالوصول إلى ملخص المزاج عند وجود اشتراك عائلي مؤهل وفعّال.",
    "Allow this Family Member to access an activity summary when an eligible Family subscription is active.": "السماح لفرد العائلة بالوصول إلى ملخص الأنشطة عند وجود اشتراك عائلي مؤهل وفعّال.",
    "Allow the limited, predefined Family Support Messages feature. This does not enable open chat.": "السماح بميزة رسائل الدعم العائلية المحدودة والمحددة مسبقًا. لا يتيح ذلك محادثة مفتوحة.",
    "Record permission for the future safety workflow. This does not authorize disclosure; Admin Safety Team review remains required.": "تسجيل الإذن لمسار السلامة المستقبلي. لا يسمح ذلك بالإفصاح؛ وتبقى مراجعة فريق السلامة الإداري مطلوبة.",
    "Allow future eligible Family consultation requests. Separate consent for each request will still be required.": "السماح بطلبات الاستشارة العائلية المؤهلة مستقبلًا. ستظل هناك حاجة إلى موافقة مستقلة لكل طلب.",
    "Permission granted": "ممنوح", "Permission not granted": "غير ممنوح", "Permission revoked": "تم سحب الإذن", "Feature not yet available": "الميزة غير متاحة بعد", "Subscription required": "يتطلب اشتراكًا", "Subscription expired": "انتهى الاشتراك", "Available": "متاح", "No wellness records available": "لا توجد سجلات عافية متاحة", "Admin Safety Team review required": "تتطلب مراجعة فريق السلامة الإداري", "Specific request consent required; feature not yet available": "تتطلب موافقة خاصة بالطلب؛ والميزة غير متاحة بعد",
    "No accepted connections": "لا توجد اتصالات مقبولة", "Accepted connections will appear here. A connection alone does not grant access to wellness information.": "ستظهر الاتصالات المقبولة هنا. الاتصال وحده لا يمنح حق الوصول إلى معلومات العافية.", "Shared data available": "تتوفر بيانات مشتركة", "No shared data": "لا توجد بيانات مشتركة", "Select a loved one": "اختر شخصًا عزيزًا", "View summary": "عرض الملخص", "Shared categories": "الفئات المشتركة", "None": "لا يوجد", "None available": "لا توجد فئات متاحة", "Summary period": "الفترة الزمنية للملخص", "Previous 7 days": "الأيام السبعة السابقة", "Mood check-ins": "تسجيلات المزاج", "Completed activities": "الأنشطة المكتملة", "Completion rate": "نسبة الإنجاز", "Great": "رائع", "Good": "جيد", "Okay": "مقبول", "Low": "منخفض", "Anxious": "قلق"
  });
  Object.assign(dictionary, {
    "Family Space":"مساحة العائلة", "Family Dashboard":"لوحة العائلة", "Sign out":"تسجيل الخروج",
    "Help & Support":"المساعدة والدعم",
    "Care for yourself, too.":"اعتنِ بنفسك أيضًا.", "Explore safety guidance":"استكشف إرشادات السلامة",
    "Recent notifications":"الإشعارات الأخيرة", "Toggle Family Portal navigation":"تبديل قائمة بوابة العائلة",
    "Close navigation":"إغلاق القائمة", "FAMILY SPACE":"مساحة العائلة",
    "Being there makes a difference.":"وجودك بجانبهم يصنع فرقًا.",
    "Welcome,":"مرحبًا،", "Explore ways to support your loved ones while respecting their choices.":"استكشف طرق دعم أحبائك مع احترام خياراتهم.",
    "Explore supportive guidance":"استكشف الإرشادات الداعمة", "YOUR OVERVIEW":"نظرة عامة",
    "Family at a glance":"العائلة في لمحة", "Connected loved ones":"الأحباء المرتبطون",
    "Connections with shared data":"اتصالات لديها بيانات مشتركة", "Pending invitations":"الدعوات المعلقة",
    "Upcoming confirmed sessions":"الجلسات المؤكدة القادمة", "Connections and consent":"الاتصالات والموافقة",
    "Connect by email to start. A connection does not grant sharing permission.":"ابدأ بالاتصال عبر البريد. لا يمنح الاتصال إذن المشاركة.",
    "Review connections":"راجع الاتصالات", "Shared wellness updates":"تحديثات العافية المشتركة",
    "Only with current consent":"بالموافقة السارية فقط",
    "Shared summaries appear only when permissions and subscription eligibility allow them.":"تظهر الملخصات عند توفر الأذونات وأهلية الاشتراك.",
    "Mood summary":"ملخص المزاج", "Activity summary":"ملخص الأنشطة",
    "Mood and activity permissions are separate. Missing records do not indicate wellbeing.":"أذونات المزاج والأنشطة منفصلة. غياب السجلات لا يدل على مستوى العافية.",
    "FAMILY & SUPPORT SERVICES":"خدمات العائلة والدعم", "Explore your resources":"استكشف مواردك",
    "Explore educational resources at your own pace.":"استكشف الموارد التعليمية بالوتيرة التي تناسبك.",
    "Read general guidance. Automated AI guidance is not connected.":"اقرأ الإرشادات العامة. الإرشاد الآلي بالذكاء الاصطناعي غير متصل.",
    "Explore general family guidance.":"استكشف الإرشادات العائلية العامة.",
    "Prepare for supportive conversations.":"استعد لمحادثات داعمة.",
    "Review connections and sharing permissions.":"راجع الاتصالات وصلاحيات المشاركة.",
    "Review requests and confirmed sessions.":"راجع الطلبات والجلسات المؤكدة.",
    "Find guidance for urgent situations.":"اعثر على إرشادات للحالات العاجلة.",
    "Explore learning":"استكشف التعلم", "Open guidance":"افتح الإرشادات", "Explore practice":"استكشف التدريب",
    "Open consultations":"افتح الاستشارات", "Open safety guidance":"افتح إرشادات السلامة",
    "Support messages":"رسائل الدعم", "Daily preset-message allowance":"الحد اليومي للرسائل المحددة مسبقًا",
    "No accepted connection currently has Support Messages permission.":"لا يوجد اتصال مقبول لديه إذن رسائل الدعم حاليًا.",
    "remaining today":"متبقية اليوم", "Review support options":"راجع خيارات الدعم",
    "Upcoming consultations":"الاستشارات القادمة", "Confirmed session schedule":"جدول الجلسات المؤكدة",
    "No confirmed sessions scheduled.":"لا توجد جلسات مؤكدة مجدولة.", "consultation requests":"طلبات استشارة",
    "Review consultations":"راجع الاستشارات", "unread":"غير مقروء",
    "No notifications yet.":"لا توجد إشعارات بعد.", "View all notifications":"عرض كل الإشعارات",
    "Mark as read":"تحديد كمقروء", "Mark all as read":"تحديد الكل كمقروء",
    "Connection requests":"طلبات الاتصال", "Incoming":"واردة", "Outgoing":"صادرة",
    "Request sent":"أُرسل الطلب", "No pending invitations.":"لا توجد دعوات معلقة.",
    "Review invitations":"راجع الدعوات", "Family subscription and sharing":"اشتراك العائلة والمشاركة",
    "Subscription status":"حالة الاشتراك",
    "General learning and safety guidance remain available. Shared summaries require current consent and an eligible subscription.":"يبقى التعلم العام وإرشادات السلامة متاحين. تتطلب الملخصات موافقة سارية واشتراكًا مؤهلًا.",
    "Review account settings":"راجع إعدادات الحساب", "Need urgent support?":"هل تحتاج إلى دعم عاجل؟",
    "If someone may be in immediate danger, contact local emergency services or go to the nearest emergency department. Nafas does not monitor emergencies.":"إذا كان شخص ما في خطر فوري، اتصل بخدمات الطوارئ المحلية أو توجه إلى أقرب قسم طوارئ. لا يراقب نفَس حالات الطوارئ."
  });
  const reverse = Object.fromEntries(Object.entries(dictionary).map(([en, ar]) => [ar, en]));
  const originalText = new WeakMap(), originalAttributes = new WeakMap();
  const templates = Object.entries(dictionary).filter(([key]) => key.includes("{"));
  let language = (() => { try { const key = accountLanguageKey(); const serverLanguage = document.documentElement.dataset.preferredLanguage; return (serverLanguage === "ar" || serverLanguage === "en" ? serverLanguage : null) || localStorage.getItem(key) || (key !== storageKey ? window.NafasFamilyState?.read("profile", {})?.language : null) || "ar"; } catch (_) { return "ar"; } })();
  if (language !== "ar" && language !== "en") language = "ar";

  function interpolate(template, values) {
    return template.replace(/\{(\w+)\}/g, (_, key) => values && values[key] != null ? String(values[key]) : `{${key}}`);
  }
  function translate(value, targetLanguage = language, values) {
    const normalized = String(value).replace(/\s+/g, " ").trim();
    let translated;
    if (targetLanguage === "ar") {
      translated = dictionary[normalized];
      if (!translated) {
        const template = templates.find(([key]) => extractTemplate(key, normalized) !== null);
        if (template) translated = interpolate(template[1], extractTemplate(template[0], normalized));
      }
    } else translated = reverse[normalized];
    if (!translated) return value;
    return interpolate(translated, values);
  }
  function extractTemplate(template, value) {
    const names = [...template.matchAll(/\{(\w+)\}/g)].map((m) => m[1]);
    const pieces = template.split(/\{\w+\}/g).map((piece) => piece.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"));
    const match = new RegExp("^" + pieces.join("([\\s\\S]*?)") + "$").exec(value);
    if (!match) return null;
    return Object.fromEntries(names.map((name, index) => [name, match[index + 1]]));
  }
  function translateNode(node) {
    if (!node || !node.parentElement || node.parentElement.closest(".academy-main") || node.parentElement.closest("script,style,textarea,input,select,option[data-user-value],[data-i18n-ignore]")) return;
    if (!originalText.has(node)) originalText.set(node, node.nodeValue);
    const source = originalText.get(node);
    const updated = translate(source);
    if (updated !== node.nodeValue) node.nodeValue = updated;
  }
  function translateAttributes(root = document) {
    const elements = [root, ...root.querySelectorAll("[placeholder],[title],[aria-label],[alt]")].filter((el) => el && el.nodeType === 1);
    elements.forEach((element) => {
      if (element.closest?.(".academy-main,[data-i18n-ignore]")) return;
      if (!originalAttributes.has(element)) originalAttributes.set(element, new Map());
      const originals = originalAttributes.get(element);
      ["placeholder", "title", "aria-label", "alt"].forEach((name) => {
        if (element.hasAttribute(name)) {
          if (!originals.has(name)) originals.set(name, element.getAttribute(name));
          element.setAttribute(name, translate(originals.get(name)));
        }
      });
      if (element.matches("button[value],input[type=submit][value],input[type=button][value]") && element.hasAttribute("value")) element.value = translate(element.value);
    });
  }
  function localizeTree(root = document) {
    if (root.nodeType === 3) { translateNode(root); return; }
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    while (walker.nextNode()) translateNode(walker.currentNode);
    translateAttributes(root.nodeType === 1 ? root : document);
  }
  function updateSwitcher() {
    document.querySelectorAll("[data-family-language]").forEach((button) => {
      const active = button.dataset.familyLanguage === language;
      button.setAttribute("aria-pressed", String(active));
    });
    document.querySelectorAll("[data-language-choice]").forEach((button) => {
      if (button.closest(".academy-main")) button.setAttribute("aria-pressed", String(button.dataset.languageChoice === language));
    });
  }
  function setLanguage(nextLanguage) {
    if (nextLanguage !== "ar" && nextLanguage !== "en") return;
    language = nextLanguage;
    try { localStorage.setItem(accountLanguageKey(), language); } catch (_) {}
    if (window.NafasFamilyState?.activeAccount?.()?.role === "family") window.NafasFamilyState.update("profile", {}, profile => ({ ...profile, language }));
    document.documentElement.lang = language;
    document.documentElement.dir = language === "ar" ? "rtl" : "ltr";
    const layout = document.querySelector(".family-layout");
    if (layout) layout.dir = language === "ar" ? "rtl" : "ltr";
    const dir = language === "ar" ? "rtl" : "ltr";
    document.querySelectorAll(".main-content").forEach((main) => { if (!main.classList.contains("academy-main")) main.dir = dir; });
    localizeTree();
    updateSwitcher();
    const title = translate(document.title, language);
    if (title !== document.title) document.title = title;
    window.dispatchEvent(new CustomEvent("nafas:language-change", { detail: { language } }));
  }
  window.addEventListener("nafas:language-change", event => {
    const token = document.querySelector('#profile-form input[name="__RequestVerificationToken"], #family-onboarding-server-form input[name="__RequestVerificationToken"]')?.value;
    const preferredLanguage = event.detail?.language;
    if (!token || (preferredLanguage !== "ar" && preferredLanguage !== "en")) return;
    fetch("/Family/UpdatePreferredLanguage", {
      method: "POST",
      credentials: "same-origin",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body: new URLSearchParams({ __RequestVerificationToken: token, preferredLanguage })
    }).catch(() => {});
  });
  function addSwitcher() {
    const existing = document.querySelector(".family-language-switch");
    const academySwitch = document.querySelector(".academy-main .language-switch");
    if (!existing && !academySwitch) {
      const actions = document.querySelector(".topbar-actions");
      if (!actions) return;
      const group = document.createElement("div"); group.className = "family-language-switch"; group.setAttribute("role", "group"); group.setAttribute("aria-label", "Language");
      ["ar", "en"].forEach((code) => {
        const button = document.createElement("button"); button.type = "button"; button.dataset.familyLanguage = code; button.textContent = code.toUpperCase(); button.setAttribute("aria-label", code === "ar" ? "العربية" : "English");
        button.addEventListener("click", () => setLanguage(code)); group.append(button);
      });
      actions.append(group);
    }
    document.querySelectorAll("[data-language-choice]").forEach((button) => button.addEventListener("click", () => setLanguage(button.dataset.languageChoice)));
  }

  window.NafasFamilyI18n = {
    getLanguage: () => language,
    setLanguage,
    t: (english, values) => language === "en" ? interpolate(english, values) : translate(interpolate(english, values), "ar")
  };
  document.addEventListener("DOMContentLoaded", () => {
    addSwitcher();
    setLanguage(language);
    const observer = new MutationObserver((records) => {
      records.forEach((record) => {
        if (record.type === "characterData") translateNode(record.target);
        record.addedNodes?.forEach((node) => localizeTree(node));
      });
    });
    observer.observe(document.body, { subtree: true, childList: true, characterData: true });
  });
})();
