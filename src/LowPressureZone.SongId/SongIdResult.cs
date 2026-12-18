namespace LowPressureZone.SongId;

public class SongIdResult
{
    public required string Artist { get; set; }
    public required string Title { get; set; }
    public required string Album { get; set; }
    public required  string ReleaseDate { get; set; }
    public required string Label { get; set; }
    public required string Timecode { get; set; }
    public required string Link { get; set; }
}