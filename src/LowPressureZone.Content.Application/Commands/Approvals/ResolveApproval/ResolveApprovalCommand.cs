using FastEndpoints;
using LowPressureZone.Core.Domain;
using LowPressureZone.Content.Domain.ApprovalAggregate;

namespace LowPressureZone.Content.Application.Commands.Approvals.ResolveApproval;

public sealed record ResolveApprovalCommand(Guid Id, ApprovalStatus Status, Guid UserId, string? DisplayName)
    : ICommand<DomainResult<ApprovalCommandOutcome>>;
