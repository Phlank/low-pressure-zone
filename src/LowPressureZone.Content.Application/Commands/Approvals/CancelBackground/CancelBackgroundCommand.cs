using FastEndpoints;
using LowPressureZone.Core.Domain;

namespace LowPressureZone.Content.Application.Commands.Approvals.CancelBackground;

public sealed record CancelBackgroundCommand(int StreamerId, Guid UserId, string? DisplayName, bool RemoveApproved)
    : ICommand<DomainResult<ApprovalCommandOutcome>>;
