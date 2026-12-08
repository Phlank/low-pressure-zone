using LowPressureZone.TrackLookup.Text;

namespace LowPressureZone.TrackLookup.Lookup;

/// <summary>The ordered, distinct search texts worth trying for a track; sources that search can use these.</summary>
public static class SearchQueries
{
    public static IReadOnlyList<string> For(TrackQuery query)
    {
        var queries = new List<string> { $"{query.Artist} {query.Title}".Trim() };

        var credits = VersionParser.RemixCredits(query.Title);
        if (credits.Count > 0) queries.Add($"{credits[0]} {VersionParser.BaseTitle(query.Title)}");

        return queries.Where(q => q.Length > 0).Distinct().ToList();
    }
}
