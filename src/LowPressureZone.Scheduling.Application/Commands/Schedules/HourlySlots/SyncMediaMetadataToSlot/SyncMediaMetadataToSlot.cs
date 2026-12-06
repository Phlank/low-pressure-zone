using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;

namespace LowPressureZone.Scheduling.Application.Commands.Schedules.HourlySlots.SyncMediaMetadataToSlot;

public record SyncMediaMetadataToSlot(Guid SlotId) : ICommand, ICommand<ApplicationResult<NoValue>>;