using FastEndpoints;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Identity;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Emails;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Invites.Resend;

public class PostResendInvite(
    IdentityContext identityContext,
    UserManager<AppUser> userManager,
    IEmailService emailService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/users/invites/resend/{id}");
        Roles(RoleNames.Admin, RoleNames.Organizer);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var invite = identityContext.Invitations.FirstOrDefault(invitation => invitation.Id == id);
        if (invite == null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var user = await userManager.FindByIdAsync(invite.UserId.ToString());
        if (user == null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var resendResult = invite.RecordResent(DateTime.UtcNow);
        if (resendResult.IsError)
        {
            await Send.NotFoundAsync(ct);
            return;
        }
        await userManager.SendWelcomeEmail(user, emailService);
        await identityContext.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}