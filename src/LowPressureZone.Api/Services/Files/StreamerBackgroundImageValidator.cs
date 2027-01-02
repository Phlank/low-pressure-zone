using FastEndpoints;
using FFMpegCore;
using FFMpegCore.Exceptions;

namespace LowPressureZone.Api.Services.Files;

[RegisterService<StreamerBackgroundImageValidator>(LifeTime.Singleton)]
public sealed class StreamerBackgroundImageValidator(ILogger<StreamerBackgroundImageValidator> logger)
{
    public const long MaxFileSize = 10 * 1024 * 1024;
    public const int MinimumDimension = 1024;
    public const int MaximumDimension = 4096;

    public async Task<string?> ValidateAsync(string contentType, long fileSize, string filePath, CancellationToken ct)
    {
        if (fileSize <= 0)
            return "Image file cannot be empty.";
        if (fileSize > MaxFileSize)
            return "Image must be no larger than 10 MB.";

        var normalizedContentType = contentType.ToLowerInvariant();
        if (normalizedContentType is not ("image/jpeg" or "image/png" or "image/webp"))
            return "Image must be a JPEG, PNG, or WebP file.";

        IMediaAnalysis analysis;
        try
        {
            analysis = await FFProbe.AnalyseAsync(filePath, null, null, ct);
        }
        catch (FFMpegException ex)
        {
            logger.LogWarning(ex, "Could not analyze uploaded streamer background image.");
            return "File content does not match a supported image format.";
        }

        var image = analysis.VideoStreams.Count > 0 ? analysis.VideoStreams[0] : null;
        if (image?.CodecName is not { } codecName
            || !IsExpectedCodec(normalizedContentType, codecName))
            return "File content does not match a supported image format.";

        if (image.Width < MinimumDimension || image.Height < MinimumDimension
            || image.Width > MaximumDimension || image.Height > MaximumDimension)
        {
            return "Image dimensions must be between 1024 and 4096 pixels per side.";
        }

        return null;
    }

    private static bool IsExpectedCodec(string contentType, string codecName) =>
        contentType switch
        {
            "image/jpeg" => codecName is "mjpeg" or "jpeg",
            "image/png" => codecName == "png",
            "image/webp" => codecName == "webp",
            _ => false
        };
}
