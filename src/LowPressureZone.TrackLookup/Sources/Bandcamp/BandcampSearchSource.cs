using System.Text.RegularExpressions;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Text;

namespace LowPressureZone.TrackLookup.Sources.Bandcamp;

/// <summary>
/// Bandcamp's search, several ways: the track as "artist title", as its remixer's upload, and as an album
/// named after it. When a result has the right title but doesn't
/// name the artist (labels credit releases to themselves) the closest few are opened and checked.
/// Finally the artist's own name is searched and the releases naming them are opened.
/// Stops asking as soon as a clear match is found.
/// </summary>
public sealed class BandcampSearchSource(BandcampClient client, TrackMatcher matcher) : ITrackSource
{
    private const int MaxVerified = 3;
    private const int MaxArtistReleases = 8;
    private const double ArtistNamedThreshold = 0.85;


    public string Name => "bandcamp-search";

    public async Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery query, CancellationToken ct)
    {
        var plan = SearchQueries.For(query).Select(q => (BandcampSearchKind.Track, q)).ToList();
        plan.Add((BandcampSearchKind.Album, $"{query.Artist} {query.Title}".Trim()));

        var all = new List<TrackCandidate>();
        var seen = new HashSet<string>();
        var opened = new HashSet<string>();

        foreach (var (kind, text) in plan.Distinct())
        {
            var hits = (await client.SearchAsync(text, kind, ct)).Where(h => seen.Add(h.Url)).ToList();
            var want = kind == BandcampSearchKind.Track ? "track" : "album";
            var candidates = hits.Where(h => h.Type == want || h.Type.Length == 0).Select(ToCandidate).ToList();
            var best = matcher.Best(query.Artist, query.Title, candidates);

            if (best is not null)
            {
                // The page itself gives the album a track is on, and whether there is anything to buy.
                var release = await TryReleaseAsync(best.Candidate.Url!, ct);
                all.AddRange(release is null ? [best.Candidate] : ClientRelease(release));
                if (best.Verdict == MatchVerdict.Match && !(release?.Placeholder ?? false)) return all;
                continue;
            }

            var close = candidates.Where(c => matcher.Score(query.Artist, query.Title, c).Title >= TrackMatcher.MatchTitle &&
                                              !opened.Contains(c.Url!)).Take(MaxVerified).ToList();
            foreach (var c in close)
            {
                opened.Add(c.Url!);
                if (await TryReleaseAsync(c.Url!, ct) is not { } release) continue;
                var fromRelease = ClientRelease(release);
                all.AddRange(fromRelease);
                if (matcher.Best(query.Artist, query.Title, fromRelease)?.Verdict == MatchVerdict.Match) return all;
            }
        }

        // Nothing by title: search for the artist alone and open the releases that name them.
        var names = new[] { query.Artist }.Concat(ArtistNames.Parts(query.Artist).Skip(1).Take(2))
            .Concat(VersionParser.RemixCredits(query.Title).Take(1)).Where(n => n.Length > 0).Distinct();
        foreach (var who in names)
        {
            var naming = (await client.SearchAsync(who, BandcampSearchKind.Album, ct))
                .Where(h => !opened.Contains(h.Url) && h.Type is "album" or "")
                .Where(h => matcher.Score(who, h.Name, new TrackCandidate(h.Name, [h.Artist], [h.Name, TrackMatcher.SlugWords(h.Url)])).Artist >= ArtistNamedThreshold)
                .Take(MaxArtistReleases);
            foreach (var hit in naming)
            {
                opened.Add(hit.Url);
                if (await TryReleaseAsync(hit.Url, ct) is not { } release) continue;
                var fromRelease = ClientRelease(release);
                all.AddRange(fromRelease);
                if (matcher.Best(query.Artist, query.Title, fromRelease)?.Verdict == MatchVerdict.Match) return all;
            }
        }

        return all;
    }

    private IReadOnlyList<TrackCandidate> ClientRelease(BandcampRelease release) =>
        BandcampClient.ToRelease(release).ToCandidates(Name);

    private async Task<BandcampRelease?> TryReleaseAsync(string url, CancellationToken ct) =>
        await client.GetReleaseAsync(url, ct);

    private TrackCandidate ToCandidate(BandcampSearchHit h) =>
        new(h.Name, [h.Artist], [h.Album, TrackMatcher.SlugWords(h.Url)], h.Url, Name);
}
