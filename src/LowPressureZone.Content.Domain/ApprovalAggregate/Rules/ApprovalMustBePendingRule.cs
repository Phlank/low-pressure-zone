using LowPressureZone.Core.Domain;

namespace LowPressureZone.Content.Domain.ApprovalAggregate.Rules;

public sealed class ApprovalMustBePendingRule(Approval approval) : IRule
{
    public bool IsBroken() => approval.Status != ApprovalStatus.Pending;

    public RuleError Error => new("Only pending approvals can be resolved.", nameof(Approval.Status));
}
