using LowPressureZone.TrackLookup.Matching;

namespace LowPressureZone.TrackLookup.Lookup;

/// <summary>
/// Finds the best match for "artist / title" by asking each source in order and stopping at the first
/// clear match. Rules:
/// <list type="number">
/// <item>Sources are ordered cheapest first; the first <see cref="MatchVerdict.Match"/> wins.</item>
/// <item>Otherwise the best <see cref="MatchVerdict.Check"/> across all sources is kept (highest score,
/// earliest source on ties).</item>
/// <item>A source that throws <see cref="SourceUnavailableException"/> is skipped.</item>
/// </list>
/// </summary>
public sealed class TrackLookupService(IEnumerable<ITrackSource> sources, TrackMatcher? matcher = null)
    : ITrackLookupService
{
    private static readonly LookupResult NotFound = new(MatchVerdict.None, null, null);

    private readonly ITrackSource[] _sources = sources.ToArray();
    private readonly TrackMatcher _matcher = matcher ?? new TrackMatcher();

    public async Task<LookupResult> LookupAsync(TrackQuery query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query.Title)) return NotFound;

        ScoredCandidate? check = null;
        foreach (var source in _sources)
        {
            IReadOnlyList<TrackCandidate> candidates;
            try
            {
                candidates = await source.FindAsync(query, ct);
            }
            catch (SourceUnavailableException)
            {
                continue;
            }

            var best = _matcher.Best(query.Artist, query.Title, candidates);
            if (best?.Verdict == MatchVerdict.Match)
                return new LookupResult(MatchVerdict.Match, Tag(best.Candidate, source), source.Name);
            if (best is not null && (check is null || best.Score.Sum > check.Score.Sum))
                check = best with { Candidate = Tag(best.Candidate, source) };
        }

        return check is null ? NotFound : new LookupResult(MatchVerdict.Check, check.Candidate, check.Candidate.Source);
    }

    private static TrackCandidate Tag(TrackCandidate candidate, ITrackSource source) =>
        candidate.Source is null ? candidate with { Source = source.Name } : candidate;
}