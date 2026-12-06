using LowPressureZone.Core.Domain;

namespace LowPressureZone.Scheduling.Domain.UploadedMediaAggregate.Rules;

public class CleanupRequiresLinkedMedia(UploadedMedia media) : IRule

{
    public bool IsBroken() => media.AzuraCastMediaId is null;

    public RuleError Error => new("Cannot cleanup uploaded media that is not linked to AzuraCast media");
}