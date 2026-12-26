using System.Text.RegularExpressions;
using Nafas.Services.AiDevelopment;

namespace Nafas.Services.SafetyWorkflow;

// Guidance can be broader than the criteria for attributing an internal alert.
public static class SafetySignalPolicy
{
    private static bool Match(string text, string pattern) => Regex.IsMatch(text, pattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool EligiblePersonalSignal(string text)
    {
        if (AiSafety.Route(text) != AiRisk.Crisis) return false;
        var n = AiSafety.Normalize(text);
        // Do not attribute quotations, reports about others, or explicit negation to the account.
        if (Match(n, "[\"“”«»]|\\b(?:said|says|saying|my friend|my sister|my brother|he said|she said|do not|don.t|never|not want)\\b|(?:قال|قالت|صديقي|صديقتي|اخي|اختي|لا اريد|مش بدي|ما بدي|لا اتمني|مش بفكر|ما بفكر)"))
            return false;
        return Match(n, @"\bi (?:want to die|wish i (?:was|were) dead|want to (?:kill myself|end my life)|(?:might|may|want to) (?:hurt|harm|kill) myself|do not want to live|don't want to live)\b|(?:^|\s)(?:بفكر بالانتحار|بدي انتحر|نفسي انتحر|ناوي انتحر|ناوية انتحر|اتمني الموت|بتمني الموت|بدي اموت|بدي اقتل حالي|بدي اقتل نفسي|اذي نفسي|اوذي نفسي)(?:$|\s|[.!؟?،])");
    }
}
