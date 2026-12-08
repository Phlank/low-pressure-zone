namespace LowPressureZone.TrackLookup.Sources.SoundCloud;

public sealed class SoundCloudConfiguration
{
    public const string Name = "SoundCloud";
    
    /// <summary>SoundCloud's public client_id. When empty it is found in the site's JavaScript.</summary>
    public string? ClientId { get; set; }
}