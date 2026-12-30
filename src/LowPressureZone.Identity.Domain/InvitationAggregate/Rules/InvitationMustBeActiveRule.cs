using LowPressureZone.Core.Domain;

namespace LowPressureZone.Identity.Domain.InvitationAggregate.Rules;

public sealed class InvitationMustBeActiveRule(bool isRegistered, bool isCancelled) : IRule
{
    public bool IsBroken() => isRegistered || isCancelled;
    public RuleError Error => new("Invitation is no longer active");
}