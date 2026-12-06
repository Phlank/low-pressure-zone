using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.AddMediaToPlaylist;

public record AddMediaToPlaylist(Guid Id) : ICommand<ApplicationResult<NoValue>>;