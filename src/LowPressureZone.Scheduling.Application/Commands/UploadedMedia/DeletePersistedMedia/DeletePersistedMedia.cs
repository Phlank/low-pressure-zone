using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.DeletePersistedMedia;

public record DeletePersistedMedia(int AzuraCastMediaId) : ICommand<ApplicationResult<NoValue>>;