namespace LowPressureZone.Api.Services.Files;

public sealed record CompletedUpload(Guid UserId, Guid UploadId, string FilePath, long Length, string? FileName);