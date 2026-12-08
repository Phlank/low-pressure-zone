namespace LowPressureZone.TrackLookup.Sources.Http;

/// <summary>Keys of the per-site <see cref="Pacer"/>s, and the name of the shared <see cref="IHttpClientFactory"/> client.</summary>
public static class Sites
{
    public const string SoundCloud = "soundcloud";

    public static IReadOnlyList<string> All { get; } = [SoundCloud];

    public const string HttpClientName = "tracklookup";
}
