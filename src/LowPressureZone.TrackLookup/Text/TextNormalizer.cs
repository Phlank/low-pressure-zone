using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LowPressureZone.TrackLookup.Text;

/// <summary>
/// Turns titles and names into a comparable form. Two levels:
/// <see cref="Plain"/> keeps everything (including version tags); <see cref="Normalize"/> also drops
/// version tags, "feat." credits, work-in-progress markers and bracketed format notes.
/// </summary>
public static partial class TextNormalizer
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    /// <summary>Words that mark a bracketed tag as "someone's version of this track".</summary>
    public const string VersionWords =
        @"remix|rmx|re-?mix|edit|re-?edit|bootleg|boot|flip|refix|re-?fix|rework|re-?work|re-?rub|" +
        @"remake|re-?lick|mash-?up|redo|re-?twist|re-?fit|cover|treatment|version|mix|dub|vip";

    /// <summary>Words in a tag that describe the version rather than name a person.</summary>
    public static readonly HashSet<string> Generic = Words("""
        original extended radio club instrumental vocal dub vip album single full short long clean
        dirty explicit main alternate alt demo live final new old digital vinyl bonus free download unreleased
        dubplate special mini intro outro acapella remastered remaster mono stereo official unofficial exclusive
        the a an his her their own self dubstep garage jungle dnb bass uk us deep dark heavy 140 2step ukg
        halftime breaks breakbeat techno house drill grime footwork juke trap amapiano riddim hardcore rave
        ambient acid electro bassline speed slow sped slowed reverb pitched festival tool dj edit refix flip
        bootleg remix rework mix version steppers stepper roller rollers sound system soundsystem
        """);

    /// <summary>Words that say how a track is sold or presented ("Voyage (Digital Download)" is "Voyage").</summary>
    public static readonly HashSet<string> Format = Words("""
        digital download downloads dl wav wave mp3 flac aiff 16bit 24bit bit hq hd master mastered premaster
        preorder pre order out now forthcoming soon premiere preview clip clips snippet teaser promo limited edition
        repress press pressing lp ep 7 10 12 inch only bandcamp soundcloud release released track audio stream
        streaming name your price nyp buy purchase link in bio description
        """);

    private static readonly Dictionary<char, string> Letters = new()
    {
        ['ø'] = "o", ['Ø'] = "O", ['đ'] = "d", ['Đ'] = "D", ['ł'] = "l", ['Ł'] = "L", ['æ'] = "ae", ['Æ'] = "AE",
        ['œ'] = "oe", ['Œ'] = "OE", ['ð'] = "d", ['Ð'] = "D", ['þ'] = "th", ['Þ'] = "TH", ['ı'] = "i", ['ħ'] = "h"
    };

    private const string Marks = "\u2122\u00a9\u00ae\u2117\u00b0";

    [GeneratedRegex(@"[\(\[]\s*(?:wip|w\.i\.p\.?|work in progress|forthcoming|forth\.?(?=\s))[^\)\]]*[\)\]]|(?<=\S)\s+[-–]?\s*\b(?:wip|w\.i\.p\.?)(?=\s*(?:$|[\(\[]))", Options)]
    private static partial Regex WipPattern();

    [GeneratedRegex(@"[\(\[][^\)\]]*(?:mix|edit|version|remaster|bonus|free|dub|\b(?:" + VersionWords + @")\b)[^\)\]]*[\)\]]", Options)]
    private static partial Regex AnyVersionTag();

    [GeneratedRegex(@"[\(\[]([^\)\]]*)[\)\]]")]
    private static partial Regex Bracket();

    [GeneratedRegex(@"\b(feat|ft|featuring)\b.*$", Options)]
    private static partial Regex FeaturingTail();

    [GeneratedRegex(@"[\W_]+")]
    private static partial Regex NonWord();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonAscii();

    private static HashSet<string> Words(string text) =>
        new(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);

    /// <summary>Lowercase, accents removed, "ø"-style letters transliterated, ™/©/® dropped.</summary>
    public static string Fold(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var mapped = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (Marks.Contains(ch)) mapped.Append(' ');
            else if (Letters.TryGetValue(ch, out var replacement)) mapped.Append(replacement);
            else mapped.Append(ch);
        }

        var decomposed = mapped.ToString().Normalize(NormalizationForm.FormKD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                result.Append(ch);
        return result.ToString().ToLowerInvariant();
    }

    /// <summary>
    /// Letters and digits of any alphabet, everything else a single space. A symbol written as part of a
    /// word stays ("Myca$h", "∑1"); punctuation and standalone symbols ("★ Tune ★") do not.
    /// </summary>
    public static string WordsOnly(string text)
    {
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            var attached = (i > 0 && char.IsLetterOrDigit(text[i - 1])) ||
                           (i + 1 < text.Length && char.IsLetterOrDigit(text[i + 1]));
            if (char.IsLetterOrDigit(ch) || (attached && IsNameSymbol(ch))) result.Append(ch);
            else result.Append(' ');
        }

        return string.Join(' ', result.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool IsNameSymbol(char ch) =>
        ch == '$' || (ch > 127 && CharUnicodeInfo.GetUnicodeCategory(ch) is
            UnicodeCategory.MathSymbol or UnicodeCategory.CurrencySymbol or
            UnicodeCategory.ModifierSymbol or UnicodeCategory.OtherSymbol);

    /// <summary>Everything kept, version tags included.</summary>
    public static string Plain(string? text) => WordsOnly(Fold(text));

    /// <summary>
    /// For comparing titles and names: no accents, case, punctuation, "feat. X", or version tags such as
    /// "(Original Mix)". Who made a version is checked separately (see <see cref="VersionParser"/>).
    /// </summary>
    public static string Normalize(string? text)
    {
        var original = Fold(text);
        var folded = AnyVersionTag().Replace(WipPattern().Replace(original, " "), " ");
        // A title that is nothing but a tag ("(Original Mix)") keeps its words rather than becoming empty.
        if (NonWord().Replace(folded, "").Length == 0) return WordsOnly(FeaturingTail().Replace(original, " "));
        var dropped = DropDescribingBrackets(folded);
        // If dropping leaves nothing ("(Original Mix)" alone) the brackets were the title.
        if (NonWord().Replace(dropped, "").Length > 0) folded = dropped;
        folded = FeaturingTail().Replace(folded, " ");
        return WordsOnly(folded);
    }

    /// <summary>Removes brackets holding nothing but describing words; anything else is left alone.</summary>
    private static string DropDescribingBrackets(string text) =>
        Bracket().Replace(text, m =>
        {
            var words = NonAscii().Replace(m.Groups[1].Value, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return words.Length > 0 && words.All(w => Generic.Contains(w) || Format.Contains(w)) ? " " : m.Value;
        });
}
