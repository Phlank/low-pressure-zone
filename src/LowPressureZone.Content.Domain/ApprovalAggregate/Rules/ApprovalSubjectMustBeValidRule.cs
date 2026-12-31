using LowPressureZone.Core.Domain;

namespace LowPressureZone.Content.Domain.ApprovalAggregate.Rules;

public sealed class ApprovalSubjectMustBeValidRule(ApprovalType type, Guid subjectId) : IRule
{
    public bool IsBroken() => !Enum.IsDefined(type) || subjectId == Guid.Empty;

    public RuleError Error => new("An approval must reference a valid subject and supported type.", nameof(Approval.SubjectId));
}
