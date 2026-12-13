using System.Text;
using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using tusdotnet.Stores;
using Results = LowPressureZone.Core.Results;

namespace LowPressureZone.Api.Services.Files;

/// <summary>
///     Resolves tus uploads stored per user under <see cref="UploadsConfiguration.UploadLocation" /> and hands completed
///     uploads off to <see cref="UploadsConfiguration.ProcessingLocation" />.
/// </summary>
[RegisterService<IMixUploadStore>(LifeTime.Singleton)]
public sealed class MixUploadStore(IOptions<UploadsConfiguration> options, ILogger<MixUploadStore> logger)
    : IMixUploadStore
{
    private static readonly string[] FileNameMetadataKeys = ["filename", "name"];

    private UploadsConfiguration Cfg => options.Value;

    public async Task<Result<CompletedUpload, string>> GetCompletedUploadAsync(
        Guid userId,
        Guid uploadId,
        CancellationToken ct = default)
    {
        var directory = GetUserUploadDirectory(userId);
        var fileId = ToFileId(uploadId);
        var store = new TusDiskStore(directory);

        if (!Directory.Exists(directory) || !await store.FileExistAsync(fileId, ct))
            return Results.Err<CompletedUpload>("Upload not found.");

        var length = await store.GetUploadLengthAsync(fileId, ct);
        var offset = await store.GetUploadOffsetAsync(fileId, ct);
        if (length is null || offset != length)
            return Results.Err<CompletedUpload>("Upload is not complete.");

        var file = await store.GetFileAsync(fileId, ct);
        var metadata = await file.GetMetadataAsync(ct);
        var fileName = FileNameMetadataKeys.Where(metadata.ContainsKey)
                                           .Select(key => metadata[key].GetString(Encoding.UTF8))
                                           .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));

        // TusDiskStore keeps the upload's data in a file named after the file id, next to its metadata files.
        var filePath = Path.Combine(directory, fileId);
        return Results.Ok(new CompletedUpload(userId, uploadId, filePath, length.Value, fileName));
    }

    /// <summary>
    ///     Moves the upload's data to the processing location for <paramref name="mediaId" /> and removes the remaining
    ///     tus files, so the upload can no longer be resolved or resumed.
    /// </summary>
    public async Task<Result<string, string>> MoveToProcessingAsync(
        CompletedUpload upload,
        Guid mediaId,
        CancellationToken ct = default)
    {
        var destination = GetProcessingFilePath(mediaId);
        try
        {
            Directory.CreateDirectory(Cfg.ProcessingLocation);
            File.Move(upload.FilePath, destination);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "Failed to move upload {UploadId} to {Destination}", upload.UploadId, destination);
            return Results.Err<string>("Failed to move upload for processing.");
        }

        try
        {
            await new TusDiskStore(GetUserUploadDirectory(upload.UserId))
                .DeleteFileAsync(ToFileId(upload.UploadId), ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The data is already moved; leftover tus files are removed once the upload expires.
            logger.LogWarning(ex, "Failed to delete tus files for upload {UploadId}", upload.UploadId);
        }

        return Results.Ok(destination);
    }
    
    public string GetUserUploadDirectory(Guid userId) =>
        Path.Combine(Cfg.UploadLocation, userId.ToString());

    public string GetProcessingFilePath(Guid mediaId) =>
        Path.Combine(Cfg.ProcessingLocation, mediaId.ToString("N"));

    public TusDiskStore CreateUserStore(Guid userId)
    {
        var directory = GetUserUploadDirectory(userId);
        Directory.CreateDirectory(directory);
        return new TusDiskStore(directory);
    }

    private static string ToFileId(Guid uploadId) => uploadId.ToString("N");
}