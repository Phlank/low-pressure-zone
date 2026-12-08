using System.Text.RegularExpressions;

namespace LowPressureZone.TrackLookup.Text;

/// <summary>Fuzzy comparison of already-normalized titles and names. Results are 0..1.</summary>
public static partial class Similarity
{
    /// <summary>
    /// Ceiling for titles whose numbers differ: "Hybrid Kit 6" is not "Hybrid Kit 2", however close
    /// the spelling.
    /// </summary>
    public const double NumberMismatchCeiling = 0.7;

    /// <summary>Score given to a name that is the other plus extra words ("somah" / "somah uk").</summary>
    public const double ContainedNameScore = 0.9;

    private const int MinLengthForContainment = 4;

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    /// <summary>1 - editDistance / longerLength.</summary>
    public static double Ratio(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        if (a == b) return 1;
        var longer = Math.Max(a.Length, b.Length);
        if (Math.Abs(a.Length - b.Length) * 2 > longer) return 0;
        return 1.0 - (double)EditDistance(a, b) / longer;
    }

    public static double Title(string want, string have)
    {
        var r = Ratio(want, have);
        return r > 0 && !SameNumbers(want, have) ? Math.Min(r, NumberMismatchCeiling) : r;
    }

    public static double Name(string a, string b)
    {
        var r = Ratio(a, b);
        if (r < ContainedNameScore && Math.Min(a.Length, b.Length) >= MinLengthForContainment)
        {
            var wa = a.Split(' ').ToHashSet();
            var wb = b.Split(' ').ToHashSet();
            if (wa.IsSubsetOf(wb) || wb.IsSubsetOf(wa)) r = ContainedNameScore;
        }

        return r;
    }

    /// <summary>The same numbers in both, allowing for "0538"/"538" and "10,000"/"10000".</summary>
    private static bool SameNumbers(string a, string b)
    {
        var groupsA = Digits().Matches(a).Select(m => System.Numerics.BigInteger.Parse(m.Value)).Order().ToList();
        var groupsB = Digits().Matches(b).Select(m => System.Numerics.BigInteger.Parse(m.Value)).Order().ToList();
        if (groupsA.SequenceEqual(groupsB)) return true;
        return Run(a) == Run(b);

        static string Run(string t) => string.Concat(Digits().Matches(t).Select(m => m.Value)).TrimStart('0');
    }

    private static int EditDistance(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) previous[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }
}
