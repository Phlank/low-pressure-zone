using System.Text.Json.Serialization;

namespace LowPressureZone.SongId.Clients.AudD;

public class AudDResponse
{
    public required string Status { get; set; }
    public AudDResponseResult? Result { get; set; }
}

public class AudDResponseResult
{
    public string? Artist { get; set; }
    public string? Title { get; set; }
    public string? Album { get; set; }

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; set; }

    public string? Label { get; set; }
    public string? Timecode { get; set; }

    [JsonPropertyName("song_link")]
    public string? SongLink { get; set; }
}
