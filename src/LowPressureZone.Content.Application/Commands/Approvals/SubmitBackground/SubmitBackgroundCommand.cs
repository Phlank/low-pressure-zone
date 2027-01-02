using FastEndpoints;
using LowPressureZone.Core.Domain;

namespace LowPressureZone.Content.Application.Commands.Approvals.SubmitBackground;

public sealed record SubmitBackgroundCommand(int StreamerId, Guid UserId, string? DisplayName,
                                               string S3Key, string ContentType)
    : ICommand<DomainResult<ApprovalCommandOutcome>>;
