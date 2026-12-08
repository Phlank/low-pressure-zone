namespace LowPressureZone.TrackLookup.Lookup;

public interface ITrackLookupService
{
    Task<LookupResult> LookupAsync(TrackQuery query, CancellationToken ct = default);
}