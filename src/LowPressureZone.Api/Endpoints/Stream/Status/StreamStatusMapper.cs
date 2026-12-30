using FastEndpoints;
using LowPressureZone.Stream.Status;

namespace LowPressureZone.Api.Endpoints.Stream.Status;

public class StreamStatusMapper : IResponseMapper
{
    public StreamStatusResponse FromEntity(StreamStatus status)
        => new()
        {
            IsOnline = status.IsOnline,
            IsLive = status.IsLive,
            IsStatusStale = status.IsStatusStale,
            HasCustomBackground = status.HasCustomBackground,
            BackgroundVersion = status.BackgroundVersion,
            Name = status.Name,
            Type = status.Type,
            ListenerCount = status.ListenerCount,
            StartedAt = status.StartedAt,
            DurationSeconds = status.Duration?.TotalSeconds,
            Mounts = status.Mounts
        };
}