using LowPressureZone.Core;
using tusdotnet.Stores;

namespace LowPressureZone.Api.Services.Files;

public interface IMixUploadStore
{
    string GetUserUploadDirectory(Guid userId);
    string GetProcessingFilePath(Guid mediaId);
    TusDiskStore CreateUserStore(Guid userId);

    Task<Result<CompletedUpload, string>> GetCompletedUploadAsync(
        Guid userId,
        Guid uploadId,
        CancellationToken ct = default);

    /// <summary>
    ///     Moves the upload's data to the processing location for <paramref name="mediaId" /> and removes the remaining
    ///     tus files, so the upload can no longer be resolved or resumed.
    /// </summary>
    Task<Result<string, string>> MoveToProcessingAsync(
        CompletedUpload upload,
        Guid mediaId,
        CancellationToken ct = default);
}