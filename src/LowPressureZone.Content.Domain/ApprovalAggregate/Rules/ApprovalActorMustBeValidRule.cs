using LowPressureZone.Core.Domain;

namespace LowPressureZone.Content.Domain.ApprovalAggregate.Rules;

public sealed class ApprovalActorMustBeValidRule(Guid actorId, string? actorName) : IRule
{
    public bool IsBroken() => actorId == Guid.Empty || actorName?.Length > 256;

    public RuleError Error => new("An approval actor must have a valid ID and a name no longer than 256 characters.",
                                  nameof(Approval.ResolvedById));
}
