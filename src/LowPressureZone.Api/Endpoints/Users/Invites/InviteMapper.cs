using FastEndpoints;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Identity.Domain.InvitationAggregate;
using Shouldly;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Invites;

[RegisterService<InviteMapper>(LifeTime.Singleton)]
public sealed class InviteMapper : IRequestMapper, IResponseMapper
{
    public Invitation<Guid, AppUser> ToEntity(InviteRequest request)
        => Invitation<Guid, AppUser>.Create(Guid.NewGuid(), DateTime.UtcNow);

    public InviteResponse FromEntity(Invitation<Guid, AppUser> invitation, IEnumerable<Guid> communityIds)
    {
        invitation.User.ShouldNotBeNull();
        invitation.User.Email.ShouldNotBeNull();

        return new InviteResponse
        {
            Id = invitation.Id,
            CommunityIds = communityIds,
            InvitedAt = invitation.InvitationDate,
            LastSentAt = invitation.LastSentDate,
            Email = invitation.User.Email,
            DisplayName = invitation.User.Email
        };
    }
}