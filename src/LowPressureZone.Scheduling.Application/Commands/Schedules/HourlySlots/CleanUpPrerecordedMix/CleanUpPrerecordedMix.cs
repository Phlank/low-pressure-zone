using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Domain;

namespace LowPressureZone.Scheduling.Application.Commands.Schedules.HourlySlots.CleanUpPrerecordedMix;

public record CleanUpPrerecordedMix(Guid SlotId) : ICommand<DomainResult<NoValue>>;