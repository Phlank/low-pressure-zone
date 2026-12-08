using LowPressureZone.TrackLookup.Sources.SoundCloud;

namespace LowPressureZone.TrackLookup;

public sealed class TrackLookupConfiguration
{
    public const string Name = "TrackLookup";

    public SoundCloudConfiguration SoundCloud { get; } = new();

    public bool UseSoundCloud { get; set; } = true;
}
