using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Adapter.AzuraCast.Mappers;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Factories;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.AddMediaToPlaylist;

[RegisterService<ICommandHandler<AddMediaToPlaylist, ApplicationResult<NoValue>>>(LifeTime.Scoped)]
public class AddMediaToPlaylistHandler(DataContext dataContext, IAzuraCastClient azuraCast, IAppResultFactory<AddMediaToPlaylistHandler> results)
    : ICommandHandler<AddMediaToPlaylist, ApplicationResult<NoValue>>
{
    public async Task<ApplicationResult<NoValue>> ExecuteAsync(AddMediaToPlaylist command, CancellationToken ct)
    {
        var uploadedMedia = await dataContext.UploadedMedia.FirstOrDefaultAsync(m => m.Id == command.Id, ct);
        if (uploadedMedia is null)
            return results.Err(Recoverability.Unnecessary, "Uploaded media not found");

        if (!uploadedMedia.AzuraCastMediaId.HasValue || !uploadedMedia.AzuraCastPlaylistId.HasValue)
            return results.Err(Recoverability.Unnecessary, "Uploaded media is not linked to AzuraCast media and playlist");

        var media = await azuraCast.GetMediaAsync(uploadedMedia.AzuraCastMediaId.Value);
        if (media.IsError)
            return results.Err(Recoverability.PossibleAtLaterTime, "Unable to retrieve media from AzuraCast: " +
                                                                   (media.Error.ReasonPhrase ?? media.Error.StatusCode.ToString())); 
        
        var putRequest = StationMediaMapper.ToRequest(media.Value);
        putRequest.Playlists = [uploadedMedia.AzuraCastPlaylistId.Value];
        var putResult = await azuraCast.PutMediaAsync(uploadedMedia.AzuraCastMediaId.Value, putRequest);
        if (putResult.IsError)
            return results.Err(Recoverability.PossibleAtLaterTime, "Unable to update media in AzuraCast: " +
                                                                   (putResult.Error.ReasonPhrase ?? putResult.Error.StatusCode.ToString()));
        
        return results.Ok();
    }
}