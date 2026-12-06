using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Exceptions;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Infrastructure.Messaging;
using LowPressureZone.Scheduling.Application.Commands.Broadcasts.SyncMediaMetadataToArchive;
using LowPressureZone.Scheduling.Domain.BroadcastAggregate.Events;
using Wolverine;
using Wolverine.Attributes;

namespace LowPressureZone.Scheduling.Application.Consumers.Broadcasts;

[WolverineHandler]
public class When_BroadcastArchived_SyncAzuraCastMediaMetadataConsumer(
    ICommandHandler<SyncMediaMetadataToArchiveCommand, ApplicationResult<NoValue>> sync,
    IConsumerExceptionThrower thrower)
{
    public async Task ConsumeAsync(BroadcastArchived @event, IMessageContext ctx)
    {
        var command = new SyncMediaMetadataToArchiveCommand(@event.Id);
        var result = await sync.ExecuteAsync(command, CancellationToken.None);
        thrower.ThrowIfMessagingError(result);
    }
}