using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using LowPressureZone.TrackLookup.Sources.Http;

namespace LowPressureZone.TrackLookup.Sources.Bandcamp;

/// <param name="Type">"track", "album", "artist", "label" or "".</param>
public sealed record BandcampSearchHit(string Type, string Name, string Url, string Artist, string Album, string Released);

public sealed record BandcampTrack(string Title, string Artist);

public sealed record BandcampRelease(
    string Url,
    string Title,
    string Artist,
    string Year,
    string ReleaseTitle,
    string ReleaseUrl,
    IReadOnlyList<BandcampTrack> Tracks,
    bool Placeholder,
    string? SoldAt);

/// <summary>Reads Bandcamp's public pages (there is no public API).</summary>
public static partial class BandcampParser
{
    [GeneratedRegex(@"^\s*0 track album", RegexOptions.IgnoreCase)]
    private static partial Regex ZeroTrackAlbum();

    [GeneratedRegex(@"^/(album|track)/[^/]+$")]
    private static partial Regex ExactReleasePath();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    private static HtmlDocument Load(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html ?? "");
        return doc;
    }

    private static string Clean(string url) => url.Split('?')[0].Split('#')[0].TrimEnd('/');

    private static string Text(HtmlNode? node) =>
        node is null ? "" : Spaces().Replace(HtmlEntity.DeEntitize(node.InnerText), " ").Trim();

    private static HtmlNode? ByClass(HtmlNode node, string cls) =>
        node.SelectSingleNode($".//*[contains(concat(' ', normalize-space(@class), ' '), ' {cls} ')]");

    private static string? Meta(HtmlDocument doc, string prop) =>
        (doc.DocumentNode.SelectSingleNode($"//meta[@property='{prop}']") ??
         doc.DocumentNode.SelectSingleNode($"//meta[@name='{prop}']"))?.GetAttributeValue("content", null);

    public static IReadOnlyList<BandcampSearchHit> ParseSearch(string html)
    {
        var hits = new List<BandcampSearchHit>();
        var results = Load(html).DocumentNode.SelectNodes("//li[contains(concat(' ', normalize-space(@class), ' '), ' searchresult ')]");
        foreach (var li in results ?? Enumerable.Empty<HtmlNode>())
        {
            var info = ByClass(li, "result-info") ?? li;
            var heading = ByClass(info, "heading")?.SelectSingleNode(".//a");
            var url = Text(ByClass(info, "itemurl"));
            if (url.Length == 0) url = heading?.GetAttributeValue("href", "") ?? "";
            if (heading is null || url.Length == 0) continue;
            if (!url.Contains("://")) url = "https://" + url;

            string sub = Text(ByClass(info, "subhead")), artist = "", album = "";
            if (sub.StartsWith("from ", StringComparison.Ordinal))
            {
                var by = sub.LastIndexOf(" by ", StringComparison.Ordinal);
                (album, artist) = by >= 0 ? (sub[5..by], sub[(by + 4)..]) : (sub[5..], "");
            }
            else if (sub.StartsWith("by ", StringComparison.Ordinal)) artist = sub[3..];

            var released = Text(ByClass(info, "released"));
            hits.Add(new BandcampSearchHit(Text(ByClass(info, "itemtype")).ToLowerInvariant(), Text(heading), Clean(url),
                artist.Trim(), album.Trim(), released.StartsWith("released ", StringComparison.Ordinal) ? released[9..].Trim() : released));
        }

        return hits;
    }

    /// <summary>Hits from the search box's JSON endpoint (used only when the search page is refused).</summary>
    public static IReadOnlyList<BandcampSearchHit> ParseAutocomplete(string json, string kind)
    {
        var wanted = kind switch { "t" => "track", "a" => "album", _ => "artist" };
        return JsonHelpers.TryParse(json).Child("auto").Child("results").Items()
            .Where(x => x.Str("type") == (kind == "b" ? x.Str("type") : wanted))
            .Select(x => new BandcampSearchHit(x.Str("type"), x.Str("name"),
                x.Str("item_url_path") is { Length: > 0 } p ? p : x.Str("item_url_root"), x.Str("band_name"), x.Str("album_name"), ""))
            .Where(h => h.Url.Length > 0)
            .ToList();
    }

    /// <summary>A release or track page reduced to what matching needs.</summary>
    public static BandcampRelease ParseRelease(string html, string url)
    {
        var doc = Load(html);
        string title = "", artist = "", year = "", release = "", releaseUrl = "";
        var resolvedUrl = Clean(url);
        var ldTracks = new List<BandcampTrack>();

        foreach (var script in doc.DocumentNode.SelectNodes("//script[@type='application/ld+json']") ?? Enumerable.Empty<HtmlNode>())
        {
            if (JsonHelpers.TryParse(script.InnerText) is not JsonObject ld) continue;
            if (ld.Str("name") is { Length: > 0 } name) title = name;
            if (ld.Str("datePublished") is { Length: >= 4 } date && DateTimeOffset.TryParse(date, out var d)) year = d.Year.ToString();
            if (ld.Child("byArtist").Str("name") is { Length: > 0 } by) artist = by;
            if (ld.Str("@id").StartsWith("http", StringComparison.Ordinal)) resolvedUrl = Clean(ld.Str("@id"));
            if (ld.Child("inAlbum").Str("name") is { Length: > 0 } album) release = album;
            if (ld.Child("inAlbum").Str("@id") is { } albumId && albumId.StartsWith("http", StringComparison.Ordinal))
                releaseUrl = Clean(albumId);
            foreach (var entry in ld.Child("track").Child("itemListElement").Items())
                if (entry.Child("item").Str("name") is { Length: > 0 } trackName) ldTracks.Add(new BandcampTrack(trackName, ""));
            if (ld.Str("@type") == "MusicRecording" && ldTracks.Count == 0 && title.Length > 0)
                ldTracks.Add(new BandcampTrack(title, ""));
        }

        var tralbum = JsonHelpers.TryParse(doc.DocumentNode.SelectSingleNode("//*[@data-tralbum]")?.GetAttributeValue("data-tralbum", null));
        var tracks = tralbum.Child("trackinfo").Items()
            .Where(t => t.Str("title").Length > 0)
            .Select(t => new BandcampTrack(t.Str("title"), t.Str("artist"))).ToList();
        if (tracks.Count == 0) tracks = ldTracks;

        string? soldAt = null;
        var placeholder = false;
        if (tracks.Count == 0)
        {
            soldAt = SoldElsewhere(doc, url);
            var packages = tralbum.Child("packages");
            placeholder = (packages is null || !packages.Items().Any()) && ZeroTrackAlbum().IsMatch(Meta(doc, "og:description") ?? "");
        }

        // A track page names its album in the player data too, sometimes only there.
        if (releaseUrl.Length == 0 && resolvedUrl.Contains("/track/") && tralbum.Str("album_url").Trim() is { Length: > 0 } albumLink &&
            Uri.TryCreate(new Uri(url), albumLink, out var albumUri))
            releaseUrl = Clean(albumUri.ToString());

        if (title.Length == 0) title = Meta(doc, "og:title") ?? "";
        if (artist.Length == 0) artist = tralbum.Str("artist");
        if (release.Length == 0) release = title;
        return new BandcampRelease(resolvedUrl, title, artist, year, release, releaseUrl, tracks, placeholder, soldAt);
    }

    /// <summary>
    /// A release shown on an artist's page but sold from another page (usually its label's) has no tracks
    /// and nothing to buy; the real page is its canonical link, or the same /album/ path on another host.
    /// </summary>
    private static string? SoldElsewhere(HtmlDocument doc, string url)
    {
        var here = new Uri(url);
        foreach (var link in doc.DocumentNode.SelectNodes("//link[@href]") ?? Enumerable.Empty<HtmlNode>())
        {
            var href = Clean(link.GetAttributeValue("href", ""));
            if (!Uri.TryCreate(href, UriKind.Absolute, out var there) || there.Scheme is not ("http" or "https") ||
                string.Equals(there.Host, here.Host, StringComparison.OrdinalIgnoreCase) ||
                !ExactReleasePath().IsMatch(there.AbsolutePath)) continue;
            var rel = link.GetAttributeValue("rel", "").ToLowerInvariant();
            if (rel.Contains("canonical") || there.AbsolutePath == here.AbsolutePath.TrimEnd('/')) return href;
        }

        return null;
    }
}
