using System.Text.RegularExpressions;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Http;

namespace LowPressureZone.TrackLookup.Sources.YouTube;

/// <summary>
/// YouTube's video search page (videos only), read from the data the page embeds for its own scripts.
/// The uploading channel is the artist credit; a video titled "Artist - Title" also matches through the
/// matcher's "Artist - Title" rule.
/// </summary>
public sealed partial class YouTubeSource(IHttpClientFactory httpFactory, Pacer pacer) : ITrackSource
{
    private const string SearchUrl = "https://www.youtube.com/results";
    private const int MaxResults = 20;
    private static readonly Dictionary<string, string> ConsentCookie = new() { ["Cookie"] = "SOCS=CAI; CONSENT=YES+1" };

    [GeneratedRegex(@"(?:var ytInitialData|window\[""ytInitialData""\])\s*=\s*(\{.*?\})\s*;\s*</script>", RegexOptions.Singleline)]
    private static partial Regex InitialData();

    public string Name => "youtube";

    public async Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery query, CancellationToken ct)
    {
        var text = $"{query.Artist} {query.Title}".Trim();
        var result = await httpFactory.CreateClient(Sites.HttpClientName).GetPacedAsync(pacer, $"{SearchUrl}?search_query={Uri.EscapeDataString(text)}&sp=EgIQAQ%3D%3D", ct, ConsentCookie);
        if (!result.Ok) throw new SourceUnavailableException($"YouTube search answered {(int)result.Status}");
        return Parse(result.Body);
    }

    public IReadOnlyList<TrackCandidate> Parse(string html)
    {
        if (InitialData().Match(html ?? "") is not { Success: true } m) return [];
        var found = new List<TrackCandidate>();
        foreach (var node in JsonHelpers.Descendants(JsonHelpers.TryParse(m.Groups[1].Value)))
        {
            if (node["videoRenderer"] is not { } v || v.Str("videoId") is not { Length: > 0 } id) continue;
            var channel = Runs(v, "ownerText") is { Length: > 0 } owner ? owner : Runs(v, "longBylineText");
            found.Add(new TrackCandidate(Runs(v, "title"), [channel], [], $"https://www.youtube.com/watch?v={id}", Name));
        }

        return found.DistinctBy(c => c.Url).Take(MaxResults).ToList();
    }

    private static string Runs(System.Text.Json.Nodes.JsonNode video, string key)
    {
        var node = video.Child(key);
        var runs = string.Concat(node.Child("runs").Items().Select(r => r.Str("text")));
        return runs.Length > 0 ? runs : node.Str("simpleText");
    }
}
