using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.Broadcasts.SyncMediaMetadataToArchive;

public record SyncMediaMetadataToArchiveCommand(Guid Id) : ICommand<ApplicationResult<NoValue>>;