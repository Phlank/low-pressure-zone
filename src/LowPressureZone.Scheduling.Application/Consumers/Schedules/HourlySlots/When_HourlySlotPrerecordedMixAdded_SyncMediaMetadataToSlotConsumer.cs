using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Infrastructure.Messaging;
using LowPressureZone.Scheduling.Application.Commands.Schedules.HourlySlots.SyncMediaMetadataToSlot;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity.Events;
using Wolverine;
using Wolverine.Attributes;

namespace LowPressureZone.Scheduling.Application.Consumers.Schedules.HourlySlots;

[WolverineHandler]
public class When_HourlySlotPrerecordedMixAdded_SyncMediaMetadataToSlotConsumer(
    ICommandHandler<SyncMediaMetadataToSlot, ApplicationResult<NoValue>> sync,
    IConsumerExceptionThrower thrower)
{
    public async Task ConsumeAsync(HourlySlotPrerecordedMixAdded @event, IMessageContext ctx)
    {
        var command = new SyncMediaMetadataToSlot(@event.Id);
        var result = await sync.ExecuteAsync(command, CancellationToken.None);
        thrower.ThrowIfMessagingError(result);
    }
}