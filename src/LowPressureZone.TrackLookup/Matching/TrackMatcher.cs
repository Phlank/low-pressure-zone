using LowPressureZone.TrackLookup.Text;

namespace LowPressureZone.TrackLookup.Matching;

/// <summary>
/// Decides whether a candidate is the wanted track. Rules:
/// <list type="number">
/// <item>Titles and artists are compared normalized.</item>
/// <item>The artist matches through the credit's parts, a "Label - Title" prefix, or by
/// appearing in the candidate's context text.</item>
/// <item>Asked for someone's remix: the candidate must name that person, and then they count as the artist;
/// otherwise the title score is capped. Asked for the plain track: a remix of it is capped lower.</item>
/// <item>A VIP and its original are different recordings, never an exact match for each other.</item>
/// <item>Thresholds below turn the two scores into Match, Check or None.</item>
/// </list>
/// </summary>
public sealed class TrackMatcher
{
    public const double MatchTitle = 0.88;
    public const double MatchArtist = 0.85;
    public const double CheckTitleStrongArtist = 0.88;
    public const double CheckArtistWeakTitle = 0.55;
    public const double CheckTitleWeak = 0.75;

    /// <summary>Title cap when the wrong version is on offer (someone else's remix, a different VIP).</summary>
    private const double WrongVersionCap = 0.7;

    /// <summary>Title cap when a version is on offer but the plain track was asked for.</summary>
    private const double UnaskedVersionCap = 0.8;

    private const double ArtistFoundInContext = 0.9;
    private const double ArtistUnspecified = 0.6;


    public MatchScore Score(string artist, string title, TrackCandidate candidate)
    {
        var wantTitle = TextNormalizer.Normalize(title);
        var wanted = ArtistNames.Parts(artist);
        var name = candidate.Name;
        var have = candidate.Artists.SelectMany(a => ArtistNames.Parts(a)).ToList();
        double t = Similarity.Ratio(wantTitle, TextNormalizer.Normalize(name));
        // Label pages often title tracks "Artist - Title".
        var split = name.IndexOf(" - ", StringComparison.Ordinal);
        if (split >= 0)
        {
            t = Math.Max(t, Similarity.Ratio(wantTitle, TextNormalizer.Normalize(name[(split + 3)..])));
            have.AddRange(ArtistNames.Parts(name[..split]));
        }

        var a = wanted.SelectMany(w => have.Select(h => Similarity.Ratio(w, h))).DefaultIfEmpty(0).Max();
        if (a < ArtistFoundInContext && wanted.Count > 0)
        {
            var around = " " + string.Join(' ', candidate.Context.Where(c => !string.IsNullOrEmpty(c)).Select(TextNormalizer.Normalize)) + " ";
            if (wanted.Any(w => w.Length >= 2 && around.Contains($" {w} "))) a = ArtistFoundInContext;
        }

        if (wanted.Count == 0) a = ArtistUnspecified;

        var makers = ArtistNames.RemixerNames(title);
        if (makers.Count > 0)
        {
            var told = " " + string.Join(' ', new[] { name }.Concat(candidate.Artists).Concat(candidate.Context)
                .Where(x => !string.IsNullOrEmpty(x)).Select(TextNormalizer.Plain)) + " ";
            if (makers.Any(m => told.Contains($" {m} "))) a = Math.Max(a, ArtistFoundInContext);
            else t = Math.Min(t, WrongVersionCap);
        }
        else if (ArtistNames.RemixerNames(name).Count > 0)
        {
            t = Math.Min(t, UnaskedVersionCap);
        }

        if (!VersionParser.SameVip(title, name)) t = Math.Min(t, WrongVersionCap);
        else if (VersionParser.VipWords(title) is null && VersionParser.VipWords(name) is not null)
            t = Math.Min(t, UnaskedVersionCap);

        return new MatchScore(t, a);
    }

    public static MatchVerdict Judge(MatchScore s)
    {
        if (s.Title >= MatchTitle && s.Artist >= MatchArtist) return MatchVerdict.Match;
        if ((s.Title >= CheckTitleStrongArtist && s.Artist >= CheckArtistWeakTitle) ||
            (s.Title >= CheckTitleWeak && s.Artist >= MatchArtist)) return MatchVerdict.Check;
        return MatchVerdict.None;
    }

    /// <summary>The best acceptable candidate: Match before Check, then by combined score. Null if none qualify.</summary>
    public ScoredCandidate? Best(string artist, string title, IEnumerable<TrackCandidate> candidates) =>
        candidates
            .Select(c => { var s = Score(artist, title, c); return new ScoredCandidate(c, s, Judge(s)); })
            .Select(x => x.Candidate.Unavailable && x.Verdict == MatchVerdict.Match ? x with { Verdict = MatchVerdict.Check } : x)
            .Where(x => x.Verdict != MatchVerdict.None)
            .OrderByDescending(x => x.Verdict).ThenByDescending(x => x.Score.Sum)
            .FirstOrDefault();

    /// <summary>
    /// Is the wanted track on this release? A release's own artist and a "Artist - Title" release title
    /// both count as artist credits for each of its tracks. With no track list, the release title is compared.
    /// </summary>
    public ScoredCandidate? FindOnRelease(string artist, string title, Release release) =>
        Best(artist, title, release.ToCandidates());

    /// <summary>The readable part of an address: ".../album/dno021-kercha-open-the-door" gives "dno021 kercha open the door".</summary>
    public static string SlugWords(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        var path = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : url;
        return path.TrimEnd('/').Split('/')[^1].Replace('-', ' ');
    }
}
