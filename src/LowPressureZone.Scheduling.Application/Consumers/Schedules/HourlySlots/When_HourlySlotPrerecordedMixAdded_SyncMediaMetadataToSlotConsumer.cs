using Amazon.Runtime.Internal.Util;
using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Exceptions;
using LowPressureZone.Core;
using LowPressureZone.Data;
using LowPressureZone.Scheduling.Application.Commands.Schedules.HourlySlots.SyncMediaMetadataToSlot;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity.Events;
using Microsoft.Extensions.Logging;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.EntityFrameworkCore;

namespace LowPressureZone.Scheduling.Application.Consumers.Schedules.HourlySlots;

[WolverineHandler]
public class When_HourlySlotPrerecordedMixAdded_SyncMediaMetadataToSlotConsumer(
    ICommandHandler<SyncMediaMetadataToSlot, Result<string>> sync,
    ILogger<When_HourlySlotPrerecordedMixAdded_SyncMediaMetadataToSlotConsumer> logger)
{
    public async Task ConsumeAsync(HourlySlotPrerecordedMixAdded @event, IMessageContext ctx)
    {
        var command = new SyncMediaMetadataToSlot(@event.Id);
        try
        {
            await sync.ExecuteAsync(command, CancellationToken.None);
        }
        catch (AzuraCastStateException ex)
        {
            logger.LogWarning("Failed to sync media metadata for slot {SlotId}: {Message}", @event.Id, ex.Message);
            await ctx.ReScheduleCurrentAsync(DateTimeOffset.Now.AddMinutes(1));
        }
    }
}