using System.Globalization;
using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Adapter.AzuraCast.Configuration;
using LowPressureZone.Adapter.AzuraCast.Exceptions;
using LowPressureZone.Adapter.AzuraCast.Mappers;
using LowPressureZone.Api.Services.AzuraCast;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Configuration;
using LowPressureZone.Infrastructure.Factories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace LowPressureZone.Scheduling.Application.Commands.Broadcasts.SyncMediaMetadataToArchive;

[RegisterService<ICommandHandler<SyncMediaMetadataToArchiveCommand, ApplicationResult<NoValue>>>(LifeTime.Scoped)]
public class SyncMediaMetadataToArchiveHandler(
    IDbContextOutbox<DataContext> outbox,
    IAzuraCastClient azuraCast,
    IAppResultFactory<SyncMediaMetadataToArchiveHandler> results,
    IOptions<AzuraCastInstallationConfiguration> azuraCastInstallation)
    : ICommandHandler<SyncMediaMetadataToArchiveCommand, ApplicationResult<NoValue>>
{
    public async Task<ApplicationResult<NoValue>> ExecuteAsync(SyncMediaMetadataToArchiveCommand command,
                                                               CancellationToken ct)
    {
        var broadcast = await outbox.DbContext.Broadcasts.FirstOrDefaultAsync(b => b.Id == command.Id, ct);
        if (broadcast is null)
            return results.Err(Recoverability.Unnecessary, "Broadcast not found");

        if (broadcast.UploadedMediaId is null || broadcast.UploadedMedia is null)
            return results.Err(Recoverability.Unnecessary, "Broadcast has no uploaded media");

        if (broadcast.UploadedMedia.AzuraCastMediaId is not null)
            return results.Err(Recoverability.Unnecessary,
                               "Uploaded media already linked to AzuraCast media");

        var externalBroadcasts = await azuraCast.GetBroadcastsAsync(broadcast.AzuraCastStreamerId);
        if (externalBroadcasts.IsError)
            return results.Err(Recoverability.PossibleAtLaterTime,
                               "Failed to get broadcasts from AzuraCast: " + externalBroadcasts.Error);

        var externalBroadcast = externalBroadcasts.Value.FirstOrDefault(eb => eb.Id == broadcast.AzuraCastBroadcastId);
        if (externalBroadcast is null)
            return results.Err(Recoverability.Unrecoverable, "Broadcast not found in AzuraCast");

        var listMedia = await azuraCast.ListMediaAsync(AzuraCastMediaDirectory.Archives,
                                                       broadcast.UploadedMedia.FileName);
        if (listMedia.IsError)
            return results.Err(Recoverability.PossibleAtLaterTime,
                               "Failed to list media from AzuraCast: " + listMedia.Error);

        var media = listMedia.ValueOrDefault?.FirstOrDefault(m => m.Path == broadcast.UploadedMedia.FilePath);
        if (media is null)
            return results.Err(Recoverability.Unrecoverable, "Media not found in AzuraCast" + listMedia.Error);

        if (media.Media is null)
            return results.Err(Recoverability.PossibleAtLaterTime, "Media not yet processed in AzuraCast");

        var archivePlaylistResult = await azuraCast.GetPlaylistByNameAsync(azuraCastInstallation.Value
                                                                                                .ArchivePlaylistName);
        if (archivePlaylistResult.IsError)
            return results.Err(Recoverability.PossibleAtLaterTime,
                               "Failed to get archive playlist from AzuraCast: " + archivePlaylistResult.Error);
        var archivePlaylist = archivePlaylistResult.Value;

        if (broadcast.UploadedMedia.AzuraCastMediaId is null)
        {
            var link = broadcast.UploadedMedia.LinkAzuraCastMedia(media.Media.Id);
            if (link.IsError)
                return results.Err(Recoverability.PossibleWithIntervention,
                                   "Failed to link AzuraCast media: " + link.Error);
            await outbox.PublishAllAsync(link.Events);
        }

        var putRequest = StationMediaMapper.ToRequest(media.Media);
        putRequest.Artist = broadcast.AzuraCastStreamerDisplayName;
        putRequest.Title = externalBroadcast.TimestampStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        putRequest.Playlists = [archivePlaylist.Id];

        var putResult = await azuraCast.PutMediaAsync(media.Media.Id, putRequest);
        if (putResult.IsError)
            return results.Err(Recoverability.PossibleWithIntervention,
                               $"Failed to update media metadata in AzuraCast for broadcast {command.Id}: {putResult.Error.ReasonPhrase}");

        await outbox.SaveChangesAndFlushMessagesAsync(CancellationToken.None);
        return results.Ok();
    }
}