using LowPressureZone.Adapter.AzuraCast.ApiSchema;

namespace LowPressureZone.Stream.Status;

public interface IStreamBackgroundCache
{
    CachedStreamBackground? CachedBackground { get; }
    Task RefreshAsync(NowPlaying nowPlaying, CancellationToken ct);
}
