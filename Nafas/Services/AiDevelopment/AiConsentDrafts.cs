namespace Nafas.Services.AiDevelopment;

public static class AiConsentDrafts
{
    // Server-controlled development versions. A change in wording requires a new version.
    public const string Version = "dev-2026-12-v1";
    public const string PersonalVersion = "dev-personal-2026-12-v2";
    public const string JournalVersion = "dev-journal-2026-12-v1";
    public const string FamilyVersion = "dev-family-2026-12-v1";
    public static string VersionFor(AiFeature feature) =>
        feature switch { AiFeature.PersonalSupport => PersonalVersion,
            AiFeature.JournalReflection => JournalVersion, AiFeature.FamilyGuidance => FamilyVersion, _ => Version };

    public static string Text(AiFeature feature, string language)
    {
        if (feature == AiFeature.FamilyGuidance)
            return language == "en"
                ? "With your consent, the local model processes your general family guidance question. New conversation history is kept in this browser tab for this account. Do not include names or private records. AI cannot diagnose, prescribe or contact help. Consent is optional and can be withdrawn. Previously processed information cannot be recalled."
                : "بموافقتك يعالج النموذج المحلي سؤالك العام للإرشاد العائلي. يُحفظ سجل المحادثة الجديدة في علامة التبويب لهذا الحساب. لا تذكر أسماء أو سجلات خاصة. لا يشخّص النموذج ولا يصف العلاج ولا يتصل بالمساعدة. الموافقة اختيارية ويمكن سحبها، ولا يمكن استرجاع المعلومات التي عولجت سابقًا.";
        if (feature == AiFeature.JournalReflection)
            return language == "en"
                ? "If you agree, the local model processes only the journal entry you select to offer a general reflection. The reflection is temporary and is not saved. AI cannot diagnose, prescribe or contact help. Consent is optional and can be withdrawn. Withdrawal suppresses pending results where possible but cannot recall information already processed or displayed. Ordinary journaling remains available."
                : "بموافقتك يعالج النموذج المحلي التدوينة التي تختارها فقط لتقديم تأمل عام. التأمل مؤقت ولا يُحفظ. لا يستطيع النموذج التشخيص أو وصف العلاج أو الاتصال بالمساعدة. الموافقة اختيارية ويمكن سحبها. يحجب السحب النتائج الجارية قدر الإمكان ولا يسترجع ما عولج أو عُرض بالفعل. تبقى اليوميات العادية متاحة.";
        if (feature == AiFeature.PersonalSupport)
            return language == "en"
                ? "With your consent, the local model processes your message and recent messages in this conversation. Approved replies and messages are saved to your account. AI cannot diagnose, prescribe or contact help. Consent is optional and can be withdrawn. Withdrawal suppresses pending results where possible and cannot recall data already processed or delivered. Other services remain available."
                : "بموافقتك يعالج النموذج المحلي رسالتك والرسائل الأخيرة في هذه المحادثة. تُحفظ الرسائل والردود المقبولة في حسابك. لا يستطيع النموذج التشخيص أو وصف العلاج أو الاتصال بالمساعدة. الموافقة اختيارية ويمكن سحبها. يحجب السحب النتائج الجارية قدر الإمكان ولا يسترجع ما عولج أو عُرض بالفعل. تبقى الخدمات الأخرى متاحة.";
        var purpose = (feature, language == "en") switch
        {
            (AiFeature.PersonalSupport, true) => "your selected support conversation",
            (AiFeature.JournalReflection, true) => "the journal entry you select",
            (AiFeature.FamilyGuidance, true) => "your general family guidance question",
            (AiFeature.PracticeConversation, true) => "your practice response",
            (AiFeature.PersonalSupport, _) => "محادثة الدعم التي تختارها",
            (AiFeature.JournalReflection, _) => "إدخال اليومية الذي تختاره",
            (AiFeature.FamilyGuidance, _) => "سؤالك العام عن الإرشاد العائلي",
            (AiFeature.PracticeConversation, _) => "ردك في المحادثة التدريبية",
            _ => throw new ArgumentOutOfRangeException(nameof(feature))
        };
        return language == "en"
            ? $"If you agree, Nafas will process {purpose} using the local AI model to provide general, non-diagnostic support. This is optional. You can withdraw consent at any time. Withdrawal stops future processing and suppresses pending results where possible. Information already sent to the local model cannot be recalled. Journal reflections are temporary. Do you agree?"
            : $"إذا وافقت، سيعالج نفس {purpose} باستخدام النموذج المحلي لتقديم دعم عام غير تشخيصي. الموافقة اختيارية ويمكنك سحبها في أي وقت. يوقف السحب المعالجة اللاحقة ويحجب النتائج الجارية قدر الإمكان. لا يمكن استرجاع معلومات أُرسلت بالفعل للنموذج المحلي. تأملات اليوميات مؤقتة. هل توافق؟";
    }
}
