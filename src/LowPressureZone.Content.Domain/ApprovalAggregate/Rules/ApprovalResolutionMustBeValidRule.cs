using LowPressureZone.Core.Domain;

namespace LowPressureZone.Content.Domain.ApprovalAggregate.Rules;

public sealed class ApprovalResolutionMustBeValidRule(ApprovalStatus status) : IRule
{
    public bool IsBroken() => !Enum.IsDefined(status) || status == ApprovalStatus.Pending;

    public RuleError Error => new("An approval must be approved, rejected, or cancelled.", nameof(Approval.Status));
}
