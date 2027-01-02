using LowPressureZone.Core.Domain;

namespace LowPressureZone.Content.Domain.StreamerBackgroundAggregate.Rules;

public sealed class StreamerIdMustBePositiveRule(int streamerId) : IRule
{
    public bool IsBroken() => streamerId <= 0;

    public RuleError Error => new("Must be greater than zero.", nameof(StreamerBackground.StreamerId));
}
