using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Infrastructure.Messaging;
using LowPressureZone.Scheduling.Application.Commands.UploadedMedia.CleanupUploadedMedia;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity.Events;
using Wolverine.Attributes;

namespace LowPressureZone.Scheduling.Application.Consumers.Schedules.HourlySlots;

[WolverineHandler]
public class When_HourlySlotDeleted_CleanUpPrerecordedMixConsumer(
    ICommandHandler<CleanupUploadedMedia, ApplicationResult<NoValue>> handler,
    IConsumerExceptionThrower thrower)
{
    public async Task ConsumeAsync(HourlySlotDeleted @event)
    {
        if (@event.UploadedMediaId is null) return;
        var command = new CleanupUploadedMedia(@event.UploadedMediaId.Value);
        var result = await handler.ExecuteAsync(command, CancellationToken.None);
        thrower.ThrowIfMessagingError(result);
    }
}