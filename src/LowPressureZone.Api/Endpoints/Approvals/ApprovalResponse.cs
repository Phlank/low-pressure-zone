namespace LowPressureZone.Api.Endpoints.Approvals;

public sealed class ApprovalResponse
{
    public Guid Id { get; init; }
    public required string Type { get; init; }
    public required string Status { get; init; }
    public string? SubjectName { get; init; }
    public DateTimeOffset? SubmittedAt { get; init; }
    public DateTimeOffset? ResolvedAt { get; init; }
    public string? ResolvedByName { get; init; }
    public bool CanPreview { get; init; }
}
