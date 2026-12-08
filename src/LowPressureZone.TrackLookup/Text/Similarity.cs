namespace LowPressureZone.TrackLookup.Text;

/// <summary>Fuzzy comparison of already-normalized titles and names. Results are 0..1.</summary>
public static class Similarity
{
    /// <summary>1 - editDistance / longerLength.</summary>
    public static double Ratio(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        if (a == b) return 1;
        var longer = Math.Max(a.Length, b.Length);
        if (Math.Abs(a.Length - b.Length) * 2 > longer) return 0;
        return 1.0 - (double)EditDistance(a, b) / longer;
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
