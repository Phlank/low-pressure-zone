namespace LowPressureZone.Infrastructure.Configuration;

public class UploadsConfiguration
{
    public const string Name = "Uploads";
    public string UploadLocation { get; set; } = Path.Combine(Path.GetTempPath(), "lpz", "uploads");
    public string ProcessingLocation { get; set; } = Path.Combine(Path.GetTempPath(), "lpz", "processing");
    public long MaxUploadSize { get; set; } = 2147483648; // 2 GB
}