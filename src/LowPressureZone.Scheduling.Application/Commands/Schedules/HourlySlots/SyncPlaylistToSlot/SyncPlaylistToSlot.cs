using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.Schedules.HourlySlots.SyncPlaylistToSlot;

public record SyncPlaylistToSlot(Guid Id) : ICommand<Result<string>>, ICommand<ApplicationResult<string>>, ICommand<ApplicationResult<NoValue>>;