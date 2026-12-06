using LowPressureZone.Core.Domain;

namespace LowPressureZone.Scheduling.Domain.UploadedMediaAggregate.Events;

public record UploadedMediaCleanedUp(Guid UploadedMediaId, int AzuraCastMediaId, int? AzuraCastPlaylistId) : IEvent;