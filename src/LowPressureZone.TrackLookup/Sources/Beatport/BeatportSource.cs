using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Http;

namespace LowPressureZone.TrackLookup.Sources.Beatport;

/// <summary>
/// One Beatport track search, read from the page's own data. A track with a mix other than "Original Mix"
/// is titled "Name (Mix)" so remix rules apply; remixers count as artists.
/// </summary>
public sealed partial class BeatportSource(IHttpClientFactory httpFactory, Pacer pacer) : ITrackSource
{
    private const string SearchUrl = "https://www.beatport.com/search/tracks";
    private const int MaxResults = 25;

    [GeneratedRegex(@"<script[^>]*id=""__NEXT_DATA__""[^>]*>(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex NextData();

    public string Name => "beatport";

    public async Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery query, CancellationToken ct)
    {
        var text = $"{query.Artist} {query.Title}".Trim();
        var result = await httpFactory.CreateClient(Sites.HttpClientName).GetPacedAsync(pacer, $"{SearchUrl}?q={Uri.EscapeDataString(text)}&per_page={MaxResults}", ct);
        if (!result.Ok) throw new SourceUnavailableException($"Beatport answered {(int)result.Status}");
        return Parse(result.Body);
    }

    public IReadOnlyList<TrackCandidate> Parse(string html)
    {
        if (NextData().Match(html ?? "") is not { Success: true } m) return [];
        var found = new List<TrackCandidate>();
        foreach (var node in JsonHelpers.Descendants(JsonHelpers.TryParse(m.Groups[1].Value)))
        {
            var name = node.Str("track_name") is { Length: > 0 } tn ? tn : node.ContainsKey("mix_name") ? node.Str("name") : "";
            var id = node.Child("track_id")?.ToString() is { Length: > 0 } ti ? ti : node.Child("id")?.ToString() ?? "";
            if (name.Length == 0 || id.Length == 0 || node["artists"] is not JsonArray) continue;

            var mix = (node.Str("mix_name") is { Length: > 0 } mn ? mn : node.Str("mix")).Trim();
            var title = mix.Length == 0 || mix.Equals("Original Mix", StringComparison.OrdinalIgnoreCase) || mix.Equals("Original", StringComparison.OrdinalIgnoreCase)
                ? name : $"{name} ({mix})";
            var artists = JsonHelpers.Names(node["artists"], "artist_name", "name")
                .Concat(JsonHelpers.Names(node["remixers"], "artist_name", "remixer_name", "name")).ToList();
            var release = node.Child("release").Str("release_name") is { Length: > 0 } rn ? rn : node.Child("release").Str("name");
            var slug = node.Str("slug") is { Length: > 0 } s ? s : node.Str("track_slug") is { Length: > 0 } ts ? ts : "track";
            found.Add(new TrackCandidate(title, artists, [release], $"https://www.beatport.com/track/{slug}/{id}", Name));
        }

        return found.DistinctBy(c => c.Url).Take(MaxResults).ToList();
    }
}
