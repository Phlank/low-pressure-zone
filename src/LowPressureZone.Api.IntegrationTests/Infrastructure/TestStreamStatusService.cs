using LowPressureZone.Stream.Status;

namespace LowPressureZone.Api.IntegrationTests.Infrastructure;

public sealed class TestStreamStatusService : IStreamStatusService
{
    public StreamStatus? Status { get; set; }
    public CachedStreamBackground? CachedBackground { get; set; }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public void Reset()
    {
        Status = null;
        CachedBackground = null;
    }
}
