using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.DeleteLinkedPlaylist;

public record DeleteLinkedPlaylist(int AzuraCastPlaylistId) : ICommand<ApplicationResult<NoValue>>;