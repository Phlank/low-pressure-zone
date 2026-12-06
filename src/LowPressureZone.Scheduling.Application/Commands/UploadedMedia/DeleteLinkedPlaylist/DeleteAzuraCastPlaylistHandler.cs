using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.DeleteLinkedPlaylist;

public class DeleteAzuraCastPlaylistHandler : ICommandHandler<DeleteLinkedPlaylist, ApplicationResult<NoValue>>
{
    public Task<ApplicationResult<NoValue>> ExecuteAsync(DeleteLinkedPlaylist command, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}