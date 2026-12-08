using System.Text.RegularExpressions;

namespace LowPressureZone.TrackLookup.Text;

/// <summary>
/// Reads the "version" part of a title: who remixed it, and whether it is a VIP.
/// A VIP is the artist's own second version, so it credits nobody.
/// </summary>
public static partial class VersionParser
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(@"[\(\[]\s*([^\)\]]*?)\s*\b(" + TextNormalizer.VersionWords + @")\b\s*[\)\]]", Options)]
    private static partial Regex RemixTag();

    [GeneratedRegex(@"[\(\[]([^\)\]]*)\bvip\b([^\)\]]*)[\)\]]", Options)]
    private static partial Regex VipTag();

    [GeneratedRegex(@"\bvip\b")]
    private static partial Regex VipWord();

    /// <summary>
    /// Who made this version, as written, bare name first:
    /// "Temperature (River Dub Edit)" gives "River", then "River Dub".
    /// Describing words are trimmed from both ends because it can't be known whether "Dub" is part of a name.
    /// Empty for "(Original Mix)" and VIPs.
    /// </summary>
    public static IReadOnlyList<string> RemixCredits(string? title)
    {
        var credits = new List<string>();
        foreach (Match tag in RemixTag().Matches(title ?? ""))
        {
            if (tag.Groups[2].Value.Equals("vip", StringComparison.OrdinalIgnoreCase)) continue;
            var words = tag.Groups[1].Value.Replace("&", " & ").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => !IsNumber(w.Trim('.', ',', '\''))).ToList();
            var trimmed = new List<string>(words);
            while (trimmed.Count > 0 && IsDescribing(trimmed[^1])) trimmed.RemoveAt(trimmed.Count - 1);
            while (trimmed.Count > 0 && IsDescribing(trimmed[0])) trimmed.RemoveAt(0);
            if (trimmed.Count == 0) continue;
            foreach (var form in new[] { trimmed, words })
            {
                var text = string.Join(' ', form).Trim(' ', '-', '&', ',');
                if (text.Length > 0 && !credits.Contains(text)) credits.Add(text);
            }
        }

        return credits;
    }

    /// <summary>
    /// Null unless the title is a VIP; then the words naming which VIP:
    /// "Re-use, Reduce (Continental VIP)" gives ["continental"], "Thing VIP" gives [].
    /// </summary>
    public static IReadOnlyList<string>? VipWords(string? title)
    {
        if (!VipWord().IsMatch(TextNormalizer.Plain(title))) return null;
        var words = new List<string>();
        foreach (Match tag in VipTag().Matches(title ?? ""))
            words.AddRange(TextNormalizer.Plain(tag.Groups[1].Value + " " + tag.Groups[2].Value)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => !TextNormalizer.Generic.Contains(w) && !IsNumber(w)));
        return words.Distinct().ToList();
    }

    /// <summary>Is <paramref name="name"/> the VIP asked for in <paramref name="title"/>? True when the title isn't a VIP.</summary>
    public static bool SameVip(string? title, string name)
    {
        var want = VipWords(title);
        if (want is null) return true;
        if (VipWords(name) is null) return false;
        var told = $" {TextNormalizer.Plain(name)} ";
        return want.All(w => told.Contains($" {w} "));
    }

    /// <summary>The title without its remix/version tags.</summary>
    public static string BaseTitle(string? title) => RemixTag().Replace(title ?? "", " ").Trim();

    private static bool IsNumber(string word) => word.Length > 0 && word.All(char.IsDigit);

    private static bool IsDescribing(string word)
    {
        var plain = TextNormalizer.Plain(word);
        return plain.Length == 0 || TextNormalizer.Generic.Contains(plain);
    }
}
