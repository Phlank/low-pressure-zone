namespace LowPressureZone.Stream.Status;

public interface IStreamStatusService
{
    StreamStatus? Status { get; }
}