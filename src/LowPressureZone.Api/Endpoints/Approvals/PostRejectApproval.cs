using LowPressureZone.Identity.Domain;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Approvals;

public sealed class PostRejectApproval(UserManager<AppUser> userManager)
    : ResolveApprovalEndpoint(userManager, ApprovalStatus.Rejected)
{
    public override void Configure()
    {
        Post("/approvals/{id:guid}/reject");
        Roles(RoleNames.Admin, RoleNames.Organizer);
    }
}
