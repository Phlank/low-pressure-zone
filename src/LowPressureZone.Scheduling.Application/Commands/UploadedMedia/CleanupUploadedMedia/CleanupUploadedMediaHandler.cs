using System.Net;
using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Infrastructure.Factories;
using LowPressureZone.Infrastructure.Http;
using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.CleanupUploadedMedia;

[RegisterService<ICommandHandler<CleanupUploadedMedia, ApplicationResult<NoValue>>>(LifeTime.Scoped)]
public class CleanupUploadedMediaHandler(IDbContextOutbox<DataContext> outbox, IS3Adapter s3, IAzuraCastClient azuraCast, IAppResultFactory<CleanupUploadedMediaHandler> results)
    : ICommandHandler<CleanupUploadedMedia, ApplicationResult<NoValue>>
{
    public async Task<ApplicationResult<NoValue>> ExecuteAsync(CleanupUploadedMedia command, CancellationToken ct)
    {
        var media = await outbox.DbContext.UploadedMedia
                                     .FirstOrDefaultAsync(m => m.Id == command.UploadedMediaId, cancellationToken: ct);
        if (media is null)
            return results.Err(Recoverability.Unnecessary, "Uploaded media not found");
        
        var playlistId = media.AzuraCastPlaylistId;
        
        var domainResult = media.Cleanup();
        if (domainResult.IsError)
            return results.FromDomainFailure<NoValue, NoValue>(domainResult, Recoverability.PossibleWithIntervention, 
                                                               "Failed to cleanup uploaded media: " + domainResult.Error);
        
        if (playlistId.HasValue)
        {
            var deletePlaylistResult = await azuraCast.DeletePlaylistAsync(playlistId.Value);
            if (deletePlaylistResult.IsError && deletePlaylistResult.Error.StatusCode != HttpStatusCode.NotFound)
                return results.Err(Recoverability.PossibleAtLaterTime,
                                   "Failed to delete linked AzuraCast playlist: " + 
                                   deletePlaylistResult.Error.StatusCode);
        }
        
        var deleteFileResult = await s3.DeleteObjectAsync(media.FilePath, ct);
        if (deleteFileResult.HttpStatusCode.IsError() && deleteFileResult.HttpStatusCode != HttpStatusCode.NotFound)
        {
            return results.Err(Recoverability.PossibleAtLaterTime,
                               "Failed to delete media file from S3: " +
                               deleteFileResult.HttpStatusCode);
        }

        await outbox.PublishAllAsync(domainResult.Events);
        await outbox.SaveChangesAndFlushMessagesAsync(CancellationToken.None);
        return results.Ok();
    }
}