using LowPressureZone.TrackLookup.Sources.Discogs;
using LowPressureZone.TrackLookup.Sources.SoundCloud;

namespace LowPressureZone.TrackLookup;

public sealed class TrackLookupConfiguration
{
    public const string Name = "TrackLookup";
    
    public SoundCloudConfiguration SoundCloud { get; } = new();
    public DiscogsConfiguration Discogs { get; } = new();

    public bool UseBandcamp { get; set; } = true;
    public bool UseSoundCloud { get; set; } = true;
    public bool UseBeatport { get; set; }
    public bool UseYouTube { get; set; }

    /// <summary>Discogs is used only when <see cref="DiscogsConfiguration.Token"/> is set.</summary>
    public bool UseDiscogs => !string.IsNullOrWhiteSpace(Discogs.Token);
}