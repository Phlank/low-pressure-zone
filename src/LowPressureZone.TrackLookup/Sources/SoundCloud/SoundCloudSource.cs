using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Http;
using LowPressureZone.TrackLookup.Text;

namespace LowPressureZone.TrackLookup.Sources.SoundCloud;

/// <summary>
/// SoundCloud's own JSON search (the endpoint soundcloud.com calls). The public client_id the API needs
/// is embedded in the site's scripts; it is looked up, kept, and looked up again when it stops working.
/// Uploader, track title, and the permalink's words are offered as candidate credits, so a track uploaded
/// by its artist (or its remixer) matches on the uploader's name.
/// </summary>
public sealed partial class SoundCloudSource(
    IHttpClientFactory httpFactory,
    [FromKeyedServices(Sites.SoundCloud)] Pacer pacer,
    IOptions<TrackLookupConfiguration> options) : ITrackSource
{
    private const string Api = "https://api-v2.soundcloud.com";
    private const int Limit = 20;

    [GeneratedRegex(@"https://a-v2\.sndcdn\.com/assets/[A-Za-z0-9._-]+\.js")]
    private static partial Regex ScriptPattern();

    [GeneratedRegex(@"""client_id[""']?\s*[:=]\s*[""']([A-Za-z0-9]{32})[""']|client_id[""']?\s*[:=]\s*[""']([A-Za-z0-9]{32})[""']")]
    private static partial Regex ClientIdPattern();

    private static readonly Dictionary<string, string> ApiHeaders = new()
    {
        ["Accept"] = "application/json", ["Origin"] = "https://soundcloud.com", ["Referer"] = "https://soundcloud.com/"
    };

    private string? _clientId = string.IsNullOrWhiteSpace(options.Value.SoundCloud.ClientId) ? null : options.Value.SoundCloud.ClientId;

    private HttpClient Http => httpFactory.CreateClient(Sites.HttpClientName);

    public string Name => "soundcloud";

    public async Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery query, CancellationToken ct)
    {
        var texts = new List<string> { $"{query.Artist} {query.Title}".Trim() };
        if (VersionParser.RemixCredits(query.Title) is { Count: > 0 } credits)
            texts.Add($"{credits[0]} {VersionParser.BaseTitle(query.Title)}");

        var all = new List<TrackCandidate>();
        foreach (var text in texts.Distinct())
            all.AddRange(Parse(await SearchAsync(text, ct)));
        return all;
    }

    public IReadOnlyList<TrackCandidate> Parse(string json) =>
        JsonHelpers.TryParse(json).Child("collection").Items()
                   .Where(t => t.Str("permalink_url").Length > 0 && (t.Str("kind") is "" or "track"))
                   .Select(t => new TrackCandidate(
                                                   t.Str("title"),
                                                   new[]
                                                   {
                                                       t.Child("user").Str("username"),
                                                       t.Child("publisher_metadata").Str("artist")
                                                   }.Where(a => a.Length > 0).ToList(),
                                                   [TrackMatcher.SlugWords(t.Str("permalink_url"))],
                                                   t.Str("permalink_url"),
                                                   Name))
                   .ToList();

    private async Task<string> SearchAsync(string text, CancellationToken ct)
    {
        var path = $"/search/tracks?q={Uri.EscapeDataString(text)}&limit={Limit}";
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var id = await ClientIdAsync(force: attempt > 0, ct);
            var result = await Http.GetPacedAsync(pacer, $"{Api}{path}&client_id={id}", ct, ApiHeaders);
            if (result.Ok) return result.Body;
            // The key expired: fetch a fresh one and retry once.
            if ((int)result.Status is 401 or 403 && attempt == 0 &&
                string.IsNullOrWhiteSpace(options.Value.SoundCloud.ClientId)) continue;
            throw new SourceUnavailableException($"SoundCloud answered {(int)result.Status}");
        }

        throw new SourceUnavailableException("SoundCloud refused the client key");
    }

    private async Task<string> ClientIdAsync(bool force, CancellationToken ct)
    {
        if (_clientId is not null && !force) return _clientId;
        var home = await Http.GetPacedAsync(pacer, "https://soundcloud.com/", ct);
        if (!home.Ok) throw new SourceUnavailableException($"soundcloud.com answered {(int)home.Status}");
        foreach (var script in ScriptPattern().Matches(home.Body).Select(m => m.Value).Reverse())
        {
            var js = await Http.GetPacedAsync(pacer, script, ct);
            if (!js.Ok) continue;
            var match = ClientIdPattern().Match(js.Body);
            if (!match.Success) continue;
            return _clientId = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
        }

        throw new SourceUnavailableException("couldn't find a SoundCloud client key (set SoundCloudOptions.ClientId)");
    }
}