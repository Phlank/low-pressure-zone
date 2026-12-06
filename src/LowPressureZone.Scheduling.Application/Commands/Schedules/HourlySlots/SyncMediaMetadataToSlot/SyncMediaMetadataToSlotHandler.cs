using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Adapter.AzuraCast.Exceptions;
using LowPressureZone.Adapter.AzuraCast.Mappers;
using LowPressureZone.Api.Services.AzuraCast;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Core.Domain;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Factories;
using LowPressureZone.Scheduling.Application.Extensions;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity.Events;
using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace LowPressureZone.Scheduling.Application.Commands.Schedules.HourlySlots.SyncMediaMetadataToSlot;

[RegisterService<ICommandHandler<SyncMediaMetadataToSlot, ApplicationResult<NoValue>>>(LifeTime.Scoped)]
public class SyncMediaMetadataToSlotHandler(IDbContextOutbox<DataContext> outbox, IAzuraCastClient azuraCast, IAppResultFactory<SyncMediaMetadataToSlotHandler> results)
    : ICommandHandler<SyncMediaMetadataToSlot, ApplicationResult<NoValue>>
{
    public async Task<ApplicationResult<NoValue>> ExecuteAsync(SyncMediaMetadataToSlot command, CancellationToken ct)
    {
        var slot = await outbox.DbContext
                               .HourlySlots
                               .FirstOrDefaultAsync(s => s.Id == command.SlotId, CancellationToken.None);
        if (slot is null)
            return results.Err(Recoverability.Unnecessary, $"HourlySlot with Id {command.SlotId} not found.");

        if (slot.PrerecordedMix?.UploadedMedia is null)
            return results.Err(Recoverability.Unnecessary, $"HourlySlot with Id {command.SlotId} has no uploaded media.");

        if (slot.PrerecordedMix.UploadedMedia.AzuraCastMediaId is not null)
            return results.Err(Recoverability.Unnecessary, $"HourlySlot with Id {command.SlotId} already has AzuraCastMediaId.");

        var fileName = slot.PrerecordedMix.UploadedMedia.FileName;
        var listMedia = await azuraCast.ListMediaAsync(AzuraCastMediaDirectory.Prerecords, fileName);

        var media = listMedia.ValueOrDefault?.FirstOrDefault(m => m.Path == slot.PrerecordedMix.UploadedMedia.FilePath);
        if (media is null)
            return results.Err(Recoverability.PossibleAtLaterTime, "Media not found for slot");

        if (media.Media is null)
            return results.Err(Recoverability.PossibleAtLaterTime, "Media not yet processed for slot");

        if (slot.PrerecordedMix.UploadedMedia.AzuraCastMediaId is null)
        {
            var link = slot.PrerecordedMix.UploadedMedia.LinkAzuraCastMedia(media.Media.Id);
            if (link.IsError)
                return results.Err(Recoverability.PossibleAtLaterTime, $"Failed to link AzuraCast media for slot {command.SlotId}: {link.Error}");
            await outbox.PublishAllAsync(link.Events);
            await outbox.PublishAsync(new HourlySlotPrerecordedMixMediaLinked(command.SlotId));
        }

        var putRequest = StationMediaMapper.ToRequest(media.Media);
        putRequest.Artist = slot.Performer.Name;
        putRequest.Title = slot.TrackTitle;

        var putResult = await azuraCast.PutMediaAsync(media.Media.Id, putRequest);
        if (putResult.IsError)
            throw new
                IntegrationException($"Failed to update media metadata in AzuraCast for slot {command.SlotId}: {putResult.Error}");
        
        await outbox.SaveChangesAndFlushMessagesAsync(CancellationToken.None);
        return results.Ok();
    }
}