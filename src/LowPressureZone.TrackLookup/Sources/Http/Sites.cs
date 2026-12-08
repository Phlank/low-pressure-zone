namespace LowPressureZone.TrackLookup.Sources.Http;

/// <summary>Keys of the per-site <see cref="Pacer"/>s, and the name of the shared <see cref="IHttpClientFactory"/> client.</summary>
public static class Sites
{
    public const string Bandcamp = "bandcamp";
    public const string SoundCloud = "soundcloud";
    public const string YouTube = "youtube";
    public const string Beatport = "beatport";
    public const string Discogs = "discogs";

    public static IReadOnlyList<string> All { get; } = [Bandcamp, Beatport, SoundCloud, YouTube, Discogs];

    public const string HttpClientName = "tracklookup";
}