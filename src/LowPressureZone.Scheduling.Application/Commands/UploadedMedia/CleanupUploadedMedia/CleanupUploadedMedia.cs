using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.UploadedMedia.CleanupUploadedMedia;

public record CleanupUploadedMedia(Guid UploadedMediaId) : ICommand<ApplicationResult<NoValue>>;