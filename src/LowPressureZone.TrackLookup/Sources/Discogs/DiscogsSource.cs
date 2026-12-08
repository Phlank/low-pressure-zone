using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Http;
using LowPressureZone.TrackLookup.Text;

namespace LowPressureZone.TrackLookup.Sources.Discogs;

public sealed class DiscogsConfiguration
{
    /// <summary>A Discogs personal access token: Discogs only lets signed-in apps search its database.</summary>
    public string? Token { get; set; }

    /// <summary>Releases whose track list is read, per lookup.</summary>
    public int ReleasesToRead { get; set; } = 3;
}

/// <summary>
/// Releases listed on Discogs (often vinyl-only releases found nowhere else): one search by artist and
/// track, then the track lists of the first few releases by that artist. Best used last.
/// </summary>
public sealed class DiscogsSource(IHttpClientFactory httpFactory, Pacer pacer, DiscogsConfiguration configuration) : ITrackSource
{
    private const string Api = "https://api.discogs.com";
    private const double ArtistThreshold = 0.85;


    public string Name => "discogs";

    public async Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(configuration.Token)) throw new SourceUnavailableException("no Discogs access token");

        var track = VersionParser.BaseTitle(query.Title) is { Length: > 0 } b ? b : query.Title;
        var search = await GetAsync($"/database/search?type=release&artist={Uri.EscapeDataString(query.Artist)}" +
                                    $"&track={Uri.EscapeDataString(track)}&per_page=15", ct);
        var found = search.Child("results").Items().Where(x => x.Child("id") is not null)
            .Select(x => (Id: x.Child("id")!.ToString(), Title: x.Str("title"))).ToList();

        var wanted = ArtistNames.Parts(query.Artist);
        var mine = found.Where(x => wanted.Count == 0 || wanted.SelectMany(w =>
                ArtistNames.Parts(x.Title.Split(" - ")[0]).Select(h => Similarity.Ratio(w, h))).DefaultIfEmpty(0).Max() >= ArtistThreshold).ToList();

        var all = new List<TrackCandidate>();
        foreach (var x in (mine.Count > 0 ? mine : found).Take(configuration.ReleasesToRead))
            all.AddRange(Parse(await GetAsync($"/releases/{x.Id}", ct)));
        return all;
    }

    public IReadOnlyList<TrackCandidate> Parse(string json) => Parse(JsonHelpers.TryParse(json));

    private IReadOnlyList<TrackCandidate> Parse(System.Text.Json.Nodes.JsonNode? release)
    {
        var releaseArtists = JsonHelpers.Names(release.Child("artists"), "name").ToList();
        var title = release.Str("title");
        var master = release.Child("master_id")?.ToString() is { } id and not ("" or "0") ? $"https://www.discogs.com/master/{id}" : "";
        var url = master.Length > 0 ? master : release.Str("uri") is { Length: > 0 } uri ? uri : $"https://www.discogs.com/release/{release.Child("id")}";
        return release.Child("tracklist").Items()
            .Where(t => t.Str("type_") is "" or "track" && t.Str("title").Length > 0)
            .Select(t => new TrackCandidate(t.Str("title"),
                [.. JsonHelpers.Names(t.Child("artists"), "name"), .. JsonHelpers.Names(t.Child("extraartists"), "name"), .. releaseArtists],
                [title], url, Name))
            .ToList();
    }

    private async Task<System.Text.Json.Nodes.JsonNode?> GetAsync(string path, CancellationToken ct)
    {
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = $"Discogs token={configuration.Token}",
            ["Accept"] = "application/json",
            ["User-Agent"] = "LowPressureZone.TrackLookup/1.0"
        };
        var result = await httpFactory.CreateClient(Sites.HttpClientName).GetPacedAsync(pacer, Api + path, ct, headers);
        return result.Status switch
        {
            System.Net.HttpStatusCode.OK => JsonHelpers.TryParse(result.Body),
            System.Net.HttpStatusCode.Unauthorized => throw new SourceUnavailableException("Discogs refused the access token"),
            _ => throw new SourceUnavailableException($"Discogs answered {(int)result.Status}")
        };
    }
}
