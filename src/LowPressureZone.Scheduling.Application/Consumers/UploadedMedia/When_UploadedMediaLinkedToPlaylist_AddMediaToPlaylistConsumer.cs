using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Infrastructure.Messaging;
using LowPressureZone.Scheduling.Application.Commands.UploadedMedia.AddMediaToPlaylist;
using LowPressureZone.Scheduling.Domain.UploadedMediaAggregate.Events;
using Wolverine.Attributes;

namespace LowPressureZone.Scheduling.Application.Consumers.UploadedMedia;

[WolverineHandler]
public class When_UploadedMediaLinkedToPlaylist_AddMediaToPlaylistConsumer(
    ICommandHandler<AddMediaToPlaylist, ApplicationResult<NoValue>> handler,
    IConsumerExceptionThrower thrower)
{
    public async Task ConsumeAsync(UploadedMediaLinkedToPlaylist @event)
    {
        var command = new AddMediaToPlaylist(@event.Id);
        var result = await handler.ExecuteAsync(command, CancellationToken.None);
        thrower.ThrowIfMessagingError(result);
    }
}