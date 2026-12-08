using System.Text.RegularExpressions;
using LowPressureZone.TrackLookup.Text;

namespace LowPressureZone.TrackLookup.Matching;

/// <summary>Splits artist credits ("A &amp; B", "A feat. B") into the names they contain.</summary>
public static partial class ArtistNames
{
    [GeneratedRegex(@"\s*(?:,|&|\+|/|\bx\b|\bvs\.?\b|\band\b|\bfeat\.?\b|\bft\.?\b|\bfeaturing\b|\bwith\b)\s*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Separator();

    /// <summary>Normalized names in a credit: the whole thing, then each artist in it.</summary>
    public static IReadOnlyList<string> Parts(string? credit)
    {
        var parts = new[] { credit ?? "" }.Concat(Separator().Split(credit ?? ""))
                                          .Select(TextNormalizer.Normalize)
                                          .Where(p => p.Length > 0).Distinct().ToList();
        return parts;
    }

    /// <summary>Normalized names of everyone credited with a remix in the title.</summary>
    public static IReadOnlyList<string> RemixerNames(string? title) =>
        VersionParser.RemixCredits(title).SelectMany(Parts).Distinct().ToList();
}
