namespace LowPressureZone.Infrastructure.Configuration;

public class UploadsConfiguration
{
    public const string Name = "Uploads";
    public string FileLocation { get; set; } = Path.Combine(Path.GetTempPath(), "lpz");
    public long MaxUploadSize { get; set; } = 2147483648; // 2 GB
}