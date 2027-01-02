using Microsoft.Extensions.Hosting;

namespace LowPressureZone.Stream.Status;

public interface IStreamStatusService : IHostedService
{
    StreamStatus? Status { get; }
    CachedStreamBackground? CachedBackground { get; }
}