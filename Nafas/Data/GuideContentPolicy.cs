using Nafas.Models;

namespace Nafas.Data;

// Reserved keys provide Guide visibility within the existing Article schema.
public static class GuideContentPolicy
{
    private static readonly Dictionary<string, string> Prefixes = new(StringComparer.Ordinal)
    {
        ["GuidePublic"] = "ng.public.", ["GuidePersonal"] = "ng.personal.",
        ["GuideFamily"] = "ng.family.", ["GuideTherapist"] = "ng.therapist.",
        ["GuideAdmin"] = "ng.admin."
    };

    public static string? Prefix(string type) => Prefixes.GetValueOrDefault(type);
    public static string DisplayType(ManagedContent item) =>
        Prefixes.FirstOrDefault(p => item.ContentType == "Article" &&
            item.ContentKey.StartsWith(p.Value, StringComparison.Ordinal)).Key ?? item.ContentType;

    public static bool Prepare(ref string key, ref string type)
    {
        key = key?.Trim() ?? "";
        var prefix = Prefix(type);
        if (prefix is null) return !key.StartsWith("ng.", StringComparison.OrdinalIgnoreCase);
        if (key.StartsWith("ng.", StringComparison.OrdinalIgnoreCase))
        {
            if (!key.StartsWith(prefix, StringComparison.Ordinal)) return false;
        }
        else key = prefix + key;
        type = "Article";
        return key.Length > prefix.Length;
    }
}
