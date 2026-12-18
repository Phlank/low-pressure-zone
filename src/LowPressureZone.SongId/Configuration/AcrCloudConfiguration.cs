namespace LowPressureZone.SongId.Configuration;

public class AcrCloudConfiguration
{
    public const string Name = "SongId:AcrCloud";
    
    public string Host { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string AccessSecret { get; set; } = string.Empty;
}