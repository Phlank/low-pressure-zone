using LowPressureZone.TrackLookup.Matching;

namespace LowPressureZone.TrackLookup.Lookup;

/// <summary>
/// One place to look for a track (a feed, a purchase library, a site's search, an artist's catalogue).
/// A source only gathers candidates; judging them is the lookup's job.
/// Sources are tried in the order they are registered, cheapest first.
/// </summary>
public interface ITrackSource
{
    string Name { get; }

    /// <exception cref="SourceUnavailableException">The source refused or failed; it is skipped.</exception>
    Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery query, CancellationToken cancellationToken);
}