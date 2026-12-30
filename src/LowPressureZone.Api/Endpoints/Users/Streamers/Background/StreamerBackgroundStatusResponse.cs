namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class StreamerBackgroundStatusResponse
{
    public required bool HasApprovedBackground { get; set; }
    public required bool HasPendingBackground { get; set; }
}
