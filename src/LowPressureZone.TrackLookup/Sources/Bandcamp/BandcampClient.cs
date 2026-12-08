using System.Text.Json.Nodes;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Sources.Http;

namespace LowPressureZone.TrackLookup.Sources.Bandcamp;

/// <summary>Requests to Bandcamp at one shared pace.</summary>
public sealed class BandcampClient(IHttpClientFactory httpFactory, Pacer pacer)
{
    public const string SearchUrl = "https://bandcamp.com/search";
    // Used only if the search page is unavailable. Not documented by Bandcamp.
    public const string AutocompleteUrl = "https://bandcamp.com/api/bcsearch_public_api/1/autocomplete_elastic";

    private HttpClient Http => httpFactory.CreateClient(Sites.HttpClientName);

    /// <param name="kind">Track or album search.</param>
    public async Task<IReadOnlyList<BandcampSearchHit>> SearchAsync(string text, BandcampSearchKind kind, CancellationToken ct)
    {
        var kindCode = kind switch
        {
            BandcampSearchKind.Track => "t",
            BandcampSearchKind.Album => "a",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

        var page = await Http.GetPacedAsync(pacer, $"{SearchUrl}?q={Uri.EscapeDataString(text)}&item_type={kindCode}", ct);
        if (page.Ok) return BandcampParser.ParseSearch(page.Body);

        var body = new JsonObject { ["search_text"] = text, ["search_filter"] = kindCode, ["full_page"] = false, ["fan_id"] = null };
        var api = await Http.SendPacedAsync(pacer, () => new HttpRequestMessage(HttpMethod.Post, AutocompleteUrl)
            { Content = new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json") }, ct);
        if (!api.Ok) throw new SourceUnavailableException($"Bandcamp search answered {(int)page.Status}");
        return BandcampParser.ParseAutocomplete(api.Body, kindCode);
    }

    /// <summary>A release or track page; a page that only shows a release sold from a label's page gives that page.</summary>
    public async Task<BandcampRelease?> GetReleaseAsync(string url, CancellationToken ct, bool follow = true)
    {
        var page = await Http.GetPacedAsync(pacer, url, ct);
        if (!page.Ok) return null;

        var release = BandcampParser.ParseRelease(page.Body, url);
        if (release.SoldAt is not null && follow && await GetReleaseAsync(release.SoldAt, ct, follow: false) is { } real)
            release = real;
        return release;
    }

    public static Matching.Release ToRelease(BandcampRelease r) =>
        new(r.ReleaseTitle.Length > 0 ? r.ReleaseTitle : r.Title, r.Artist, r.ReleaseUrl.Length > 0 ? r.ReleaseUrl : r.Url,
            r.Tracks.Select(t => new Matching.ReleaseTrack(t.Title, t.Artist)).ToList(),
            [r.Title, Matching.TrackMatcher.SlugWords(r.Url)], r.Placeholder);
}
