using System.ComponentModel.DataAnnotations;
using LowPressureZone.Core;
using LowPressureZone.Core.Domain;
using LowPressureZone.Core.Domain.Rules;
using LowPressureZone.Identity.Domain.AppUserAggregate.Rules;
using LowPressureZone.Identity.Domain.InvitationAggregate;
using Microsoft.AspNetCore.Identity;

namespace LowPressureZone.Identity.Domain.AppUserAggregate;

public sealed partial class AppUser : IdentityUser<Guid>
{
    public const int DisplayNameMaxLength = 50;

    [MaxLength(DisplayNameMaxLength)]
    public string DisplayName { get; private set; } = string.Empty;

    public Invitation<Guid, AppUser>? Invitation { get; private set; }
    public int? StreamerId { get; private set; }

    private AppUser() { }

    private AppUser(Guid id, string userName, string email, string displayName)
    {
        Id = id;
        UserName = userName;
        Email = email;
        DisplayName = displayName;
    }

    public static DomainResult<AppUser> Create(Guid id, string userName, string email, string displayName) =>
        Rule.ApplyIntoResult(new AppUser(id, userName, email, displayName),
                             new RequiredStringRule(nameof(DisplayName), displayName),
                             new DisplayNameLengthRule(displayName));

    public DomainResult<NoValue> ChangeDisplayName(string displayName)
    {
        var result = Rule.ApplyIntoEmptyResult(new RequiredStringRule(nameof(DisplayName), displayName),
                                               new DisplayNameLengthRule(displayName));
        if (result.IsSuccess) DisplayName = displayName;
        return result;
    }

    public void LinkStreamer(int streamerId) => StreamerId = streamerId;
}