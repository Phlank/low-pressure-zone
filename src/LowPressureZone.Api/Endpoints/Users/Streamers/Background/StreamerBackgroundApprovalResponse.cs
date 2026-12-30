namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class StreamerBackgroundApprovalResponse
{
    public required int StreamerId { get; set; }
    public required string ContentType { get; set; }
    public string? DisplayName { get; set; }
}
