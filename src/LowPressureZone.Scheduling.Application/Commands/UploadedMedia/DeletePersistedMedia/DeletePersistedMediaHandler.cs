using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Infrastructure.Factories;
using LowPressureZone.Infrastructure.Http;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.DeletePersistedMedia;

[RegisterService<ICommandHandler<DeletePersistedMedia, ApplicationResult<NoValue>>>(LifeTime.Scoped)]
public class DeletePersistedMediaHandler(
    DataContext dataContext,
    IS3Adapter s3,
    IAppResultFactory<DeletePersistedMediaHandler> results)
    : ICommandHandler<DeletePersistedMedia, ApplicationResult<NoValue>>
{
    public async Task<ApplicationResult<NoValue>> ExecuteAsync(DeletePersistedMedia command, CancellationToken ct)
    {
        var media = await dataContext.UploadedMedia
                                     .FirstOrDefaultAsync(m => m.AzuraCastMediaId == command.AzuraCastMediaId,
                                                          cancellationToken: ct);
        if (media is null)
            return results.Err(Recoverability.Unnecessary, "Uploaded media with linked azuracast media not found");
        
        var deleteResult = await s3.DeleteObjectAsync(media.FilePath, ct);
        if (deleteResult.HttpStatusCode.IsError())
            return results.Err(Recoverability.PossibleWithIntervention, "Failed to delete media file from S3: " + deleteResult.HttpStatusCode);
        
        return results.Ok();
    }
}