using LowPressureZone.TrackLookup.Matching;

namespace LowPressureZone.TrackLookup.Lookup;

public sealed record LookupResult(MatchVerdict Verdict, TrackCandidate? Candidate, string? Source)
{
    public bool Found => Verdict != MatchVerdict.None;
}
