namespace LowPressureZone.TrackLookup.Matching;

/// <summary>A track someone else has: a search result, a track on a release, a catalogue entry.</summary>
/// <param name="Name">The track's title as the source writes it.</param>
/// <param name="Artists">Artist credits attached to the track (and, for tracks on a release, to the release).</param>
/// <param name="Context">
/// Free text around the track (release title, URL slug). Labels often credit a release to themselves and
/// put the artist only here; the wanted artist appearing in it as whole words counts as an artist match.
/// </param>
/// <param name="Url">Where the track can be found.</param>
/// <param name="Source">Which source produced it.</param>
/// <param name="Unavailable">Listed but nothing to get there (a placeholder page); a match on it is only a "check".</param>
/// <param name="Unavailable">Listed but nothing to get there (a placeholder page); a match on it is only a "check".</param>
public sealed record TrackCandidate(
    string Name,
    IReadOnlyList<string> Artists,
    IReadOnlyList<string> Context,
    string? Url = null,
    string? Source = null,
    bool Unavailable = false);

/// <summary>A release whose full track list is known.</summary>
public sealed record Release(
    string Title,
    string? Artist,
    string Url,
    IReadOnlyList<ReleaseTrack> Tracks,
    IReadOnlyList<string>? Context = null,
    bool Placeholder = false)
{
    /// <summary>
    /// The release's own artist and an "Artist - Title" release title both count as artist credits for
    /// each track. With no track list, the release title itself is the candidate.
    /// </summary>
    public IReadOnlyList<TrackCandidate> ToCandidates(string? source = null)
    {
        var dash = Title.IndexOf(" - ", StringComparison.Ordinal);
        var extra = new[] { Artist, dash >= 0 ? Title[..dash] : null }.OfType<string>().Where(a => a.Length > 0).ToList();
        var context = new List<string> { Title, TrackMatcher.SlugWords(Url) };
        context.AddRange(Context ?? []);

        var candidates = Tracks
            .Select(t => new TrackCandidate(t.Title, [.. new[] { t.Artist }.OfType<string>().Where(a => a.Length > 0), .. extra],
                context, Url, source, Placeholder))
            .ToList();
        if (candidates.Count == 0) candidates.Add(new TrackCandidate(Title, extra, context, Url, source, Placeholder));
        return candidates;
    }
}

public sealed record ReleaseTrack(string Title, string? Artist = null);

public enum MatchVerdict
{
    None = 0,

    /// <summary>Probably right, but a person should look.</summary>
    Check = 1,

    /// <summary>Title and artist both clearly match.</summary>
    Match = 2
}

public readonly record struct MatchScore(double Title, double Artist)
{
    /// <summary>Total used to order candidates with the same verdict.</summary>
    public double Sum => Title + Artist;
}

public sealed record ScoredCandidate(TrackCandidate Candidate, MatchScore Score, MatchVerdict Verdict);
