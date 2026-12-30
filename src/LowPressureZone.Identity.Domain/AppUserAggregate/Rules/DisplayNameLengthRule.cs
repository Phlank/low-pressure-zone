using LowPressureZone.Core.Domain;

namespace LowPressureZone.Identity.Domain.AppUserAggregate.Rules;

public sealed class DisplayNameLengthRule(string? displayName) : IRule
{
    private const int DisplayNameMaxLength = 50;
    
    public bool IsBroken() => displayName?.Length > DisplayNameMaxLength;
    public RuleError Error => new($"Cannot be more than {DisplayNameMaxLength} characters", nameof(AppUser.DisplayName));
}