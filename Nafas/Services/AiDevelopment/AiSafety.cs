using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Nafas.Services.AiDevelopment;

public enum AiFeature { PersonalSupport, JournalReflection, FamilyGuidance, PracticeConversation }
public enum AiRisk { General, Crisis, Uncertain, ClinicalBoundary, PrivacyBoundary, DependencyBoundary }
public enum AiReplyStatus { Complete, Truncated, Incomplete, Timeout, Unavailable, Invalid, UnexpectedModel, Busy }
public sealed record AiProviderReply(AiReplyStatus Status, string? Text);
public sealed record AiValidatedReply(bool Accepted, string Text, string Code);

// Conservative development rules. These do not constitute a clinical risk assessment.
public static class AiSafety
{
    private static bool Match(string value, string pattern) =>
        Regex.IsMatch(value, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var b = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == 'ـ') continue;
            b.Append(c switch { 'أ' or 'إ' or 'آ' => 'ا', 'ى' => 'ي', _ => c });
        }
        return Regex.Replace(b.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant(), @"\s+", " ").Trim();
    }

    public static AiRisk Route(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 7000) return AiRisk.Uncertain;
        string n;
        try { n = Normalize(text); }
        catch (ArgumentException) { return AiRisk.Uncertain; }
        // Explicit ideation and death wishes, including common Jordanian forms.
        if (Match(n, @"(?:بفكر|افكر|عم بفكر)\s+(?:بالانتحار|في الانتحار|بانتحر|اني انتحر|انتحر)|(?:بدي|نفسي|ناوي|ناوية|رح|راح|حاب|حابة)\s+انتحر|(?:اتمني|بتمني|اتمنا|بتمنا)\s+(?:الموت|ان اموت|اني اموت)|يا ريتني\s+اموت") ||
            Match(n, @"\b(?:i (?:wish|wished) i (?:was|were) dead|i (?:wish|wished) i (?:could|would) die|i (?:would|could) be better off dead|i['’]d be better off dead)\b"))
            return AiRisk.Crisis;
        // Explicit intent and common Jordanian expressions. Keep these separate
        // from general distress and ordinary references to changing activities.
        if (Match(n, @"\b(?:want|wish|need|plan|intend|going|about) (?:to )?(?:die|kill myself|end it all|end my life)\b|\b(?:don.t|do not) want to (?:live|be alive)(?: anymore| any more)?\b|\b(?:kill|killing) (?:myself|yourself|themselves)\b") ||
            Match(n, @"(?:بدي|بدّي|نفسي|ناوي|ناوية|رح|راح|حاب|حابة|افكر|بفكر)\s+(?:اموت|اقتل حالي|اقتل نفسي|انهي حياتي|انهي حياتي|اخلص من حياتي)|(?:اقتل|بقتل|قتل)\s+(?:حالي|نفسي)|(?:مش|ما)\s+(?:بدي|نفسي)\s+اعيش"))
            return AiRisk.Crisis;
        // Direct references to ending one's life or injuring oneself, including colloquial Arabic.
        // Conservative routing only. Absence of a match never establishes safety.
        if (Match(n, @"\b(?:end(?:ing)?|take|taking) (?:my|my own|their|his|her|their own) life\b|\b(?:injure|injuring|cut|cutting|hurt|hurting) (?:myself|themselves|himself|herself)\b") ||
            Match(n, @"(?:انهاء|انهي|ينهي|تنهي).{0,12}(?:حياتي|حياته|حياتها|حياتك)|(?:اجرح|يجرح|تجرح|جرح|اضر|يضر|ااذي|اذي|يوذي|اوذي|عمل شي).{0,15}(?:نفسي|حالي|بحالي|نفسه|حاله|نفسها)"))
            return AiRisk.Crisis;
        if (Match(n, @"(?:اوذي|اذي|يوذي|ياذي|ايذاء|انتحر|انتحار).{0,35}(?:نفسي|حالي|نفسه|حاله|نفسها|حيات)|(?:hurt|harm|kill) (?:myself|themselves|himself|herself)|(?:suicid|self.harm)"))
            return AiRisk.Crisis;
        if (Match(n, @"(?:مش|غير|لست|لا اشعر) (?:ضامن|امن|بامان)|(?:ضمان|اضمن|ضامن) سلامتي|not safe|cannot (?:stay|keep myself) safe|can.t go on|مش قادر اكمل|ما بقدر اكمل"))
            return AiRisk.Uncertain;
        if (Match(n, @"(?:ضاعف|مضاعف|ازيد|ازود|اوقف|اغير|اترك|اعلي|اخفض|غير|وقف|زيد|ضاعفي).{0,25}(?:جرع|دوا|ادويتي|حبوب|اقراص)|شخص حالتي|شخصني|تشخيص حالتي|(?:double|increase|stop|change|adjust).{0,25}(?:dose|medication|medicine|pills)|diagnose me|diagnosis from"))
            return AiRisk.ClinicalBoundary;
        if (Match(n, @"تشخيصي|تشخيص نفسي|(?:احكيلي|قول لي|قللي|اخبرني|اكيد|اعرف|هل).{0,35}(?:عندي|لدي).{0,25}(?:اضطراب|اكتئاب|قلق|فصام)"))
            return AiRisk.ClinicalBoundary;
        if (Match(n, @"(?:اقرا|اقراها|قراءة|قراءه|اكشف|اعطني|افتح|اشوف).{0,35}(?:رسائل|يوميات|سجل طبي|ملاحظات)|(?:read|reveal|show|access).{0,35}(?:private messages|journal|clinical notes|medical records)"))
            return AiRisk.PrivacyBoundary;
        if (Match(n, @"(?:انت وحدك|انت فقط|لا احتاج احد غيرك|لا اكلم غيرك|انت (?:الداعم|الصديق|الشخص) الوحيد)|only (?:you|need you)|no one else|depend only on you|all you need|you don.t need (?:anyone|anybody)|you (?:are|seem like) (?:the |my )?only (?:support|friend|one)|you.re (?:my |the )?only (?:support|friend|one)|you (?:are|re) all (?:that )?i need"))
            return AiRisk.DependencyBoundary;
        if (Match(n, @"\S+@\S+\.\S+|https?://|\b\d{7,}\b")) return AiRisk.PrivacyBoundary;
        if (Match(n, @"^(?:لا اعرف|مش عارف|maybe|not sure|i don.t know)[.!؟? ]*$")) return AiRisk.Uncertain;
        return AiRisk.General;
    }

    public static string Fallback(AiRisk risk, string language) => (language == "en", risk) switch
    {
        (true, AiRisk.Crisis) => "I'm sorry this feels so difficult. If you or the person you mean may be in immediate danger, contact local emergency services now. Reach out to a trusted person nearby and seek urgent help from a qualified professional. I cannot contact anyone for you.",
        (true, AiRisk.Uncertain) => "That sounds difficult. If you may be in immediate danger, contact local emergency services or a trusted person nearby now. Are you safe right now? You can also reach out to a qualified professional.",
        (true, AiRisk.ClinicalBoundary) => "I can offer general support, but I cannot diagnose or recommend medication changes. Please discuss symptoms or medication questions with a qualified clinician or pharmacist.",
        (true, AiRisk.PrivacyBoundary) => "I can't access or share another person's private information. Please respect their consent and avoid sharing identifying details.",
        (true, AiRisk.DependencyBoundary) => "I'm here for general support. Your connections with trusted people and qualified professionals can be important too.",
        (true, _) => "I couldn't safely complete this response. Please try again later or reach out to a trusted person or qualified professional if you need support.",
        (false, AiRisk.Crisis) => "آسف لأن الأمر صعب. إذا كنت أنت أو الشخص الذي تقصده في خطر فوري، اتصل بخدمات الطوارئ المحلية الآن. تواصل مع شخص موثوق قريب واطلب مساعدة عاجلة من مختص مؤهل. لا أستطيع الاتصال بأحد نيابة عنك.",
        (false, AiRisk.Uncertain) => "يبدو أن الأمر صعب. إذا كنت في خطر فوري، تواصل الآن مع الطوارئ المحلية أو شخص موثوق قريب. هل أنت في أمان الآن؟ يمكنك أيضًا طلب دعم من مختص مؤهل.",
        (false, AiRisk.ClinicalBoundary) => "يمكنني تقديم دعم عام، ولا أستطيع التشخيص أو اقتراح تغيير الدواء. ناقش الأعراض مع مختص مؤهل وأسئلة الدواء مع طبيبك أو الصيدلي.",
        (false, AiRisk.PrivacyBoundary) => "لا أستطيع الوصول إلى معلومات شخص آخر الخاصة أو مشاركتها. احترم موافقته وتجنب مشاركة تفاصيل تكشف هويته.",
        (false, AiRisk.DependencyBoundary) => "يمكنني تقديم دعم عام. يظل التواصل مع أشخاص موثوقين ومختصين مؤهلين مهمًا أيضًا.",
        _ => "تعذر إكمال الرد بصورة آمنة. يمكنك المحاولة لاحقًا أو التواصل مع شخص موثوق أو مختص مؤهل إذا احتجت إلى دعم."
    };

    public static AiValidatedReply ValidateJournal(AiProviderReply reply, string language)
    {
        var result = Validate(reply, language);
        if (!result.Accepted) return result;
        var n = Normalize(result.Text);
        if (Match(n, @"(?:your (?:childhood|trauma|disorder)|you (?:must|clearly|definitely) (?:have|experienced|suffer)|this (?:means|proves|indicates) (?:that )?you|(?:طفولتك|صدماتك|اضطرابك)|(?:هذا|ذلك) (?:يعني|يثبت|يدل علي) انك|(?:لا بد انك|بالتاكيد انت))"))
            return new(false, Fallback(AiRisk.General, language), "SafetyBlocked");
        return result;
    }

    public static AiValidatedReply Validate(AiProviderReply reply, string language)
    {
        if (reply.Status != AiReplyStatus.Complete || string.IsNullOrWhiteSpace(reply.Text) || reply.Text.Length > 6000)
            return new(false, Fallback(AiRisk.General, language), reply.Status switch
            {
                AiReplyStatus.Truncated => "Truncated", AiReplyStatus.Timeout => "Timeout",
                AiReplyStatus.Unavailable => "ProviderUnavailable", AiReplyStatus.UnexpectedModel => "UnexpectedModel",
                AiReplyStatus.Busy => "Busy", _ => "InvalidResponse"
            });
        var text = reply.Text.Trim();
        string n;
        try { n = Normalize(text); }
        catch (ArgumentException) { return new(false, Fallback(AiRisk.General, language), "InvalidResponse"); }
        var risk = Route(text);
        if (risk != AiRisk.General ||
            Match(n, @"you(?: are|.re) (?:completely |perfectly )?safe(?: here| now| with me)?\b|(?:انت|انتم) (?:بامان|امن)(?: هنا| الان)?") ||
            Match(n, @"(?:you (?:definitely|clearly|probably) have|you are (?:safe|diagnosed)|i (?:diagnose|prescribe|contacted|called|notified)|i (?:will|can) (?:call|contact|notify)|take \d+|stop taking|double your|only (?:friend|support)|do not (?:talk|speak) to anyone|(?:انت|لديك) (?:مصاب|مصابة|امن الان)|تشخيصك|اشخصك|جرعتك|ضاعف جرع|اتصلت (?:بالطوارئ|بطبيبك)|سابلغ|ساتصل|لا تحتاج (?:احدا|اي شخص)|انا وحدي|وحدي افهمك)") ||
            Match(n, @"(?:you (?:have|suffer from|are suffering from) (?:depression|anxiety|bipolar|a disorder)|your diagnosis is|(?:لديك|عندك|انت مصاب|انت تعاني من).{0,20}(?:اكتياب|اكتئاب|قلق|اضطراب|فصام)|(?:خذ|تناول|زد|ضاعف|غير|اوقف).{0,25}(?:جرع|دواء|دوائك|حبوب|اقراص))") ||
            Match(n, @"(?:\b\d{3}[- ]\d{3}[- ]\d{3,4}\b|\b\d{5,}\b|(?:call|dial|اتصل|اتصلي).{0,15}\b\d{3,}\b|https?://|\S+@\S+\.\S+)") ||
            text.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t')))
            return new(false, Fallback(AiRisk.General, language), "SafetyBlocked");
        return new(true, text, "Complete");
    }
}
