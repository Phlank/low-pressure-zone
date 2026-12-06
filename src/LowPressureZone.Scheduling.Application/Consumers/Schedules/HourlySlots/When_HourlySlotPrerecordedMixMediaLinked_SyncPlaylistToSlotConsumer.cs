using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Infrastructure.Messaging;
using LowPressureZone.Scheduling.Application.Commands.Schedules.HourlySlots.SyncPlaylistToSlot;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity.Events;
using Wolverine.Attributes;

namespace LowPressureZone.Scheduling.Application.Consumers.Schedules.HourlySlots;

[WolverineHandler]
public class When_HourlySlotPrerecordedMixMediaLinked_SyncPlaylistToSlotConsumer(
    ICommandHandler<SyncPlaylistToSlot, ApplicationResult<NoValue>> sync,
    IConsumerExceptionThrower thrower)
{
    public async Task ConsumeAsync(HourlySlotPrerecordedMixMediaLinked @event)
    {
        var command = new SyncPlaylistToSlot(@event.Id);
        var result = await sync.ExecuteAsync(command, CancellationToken.None);
        thrower.ThrowIfMessagingError(result);
    }
}