using FastEndpoints;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Identity;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Emails;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Invites.Resend;

public class GetResendInvite(
    UserManager<AppUser> userManager,
    IdentityContext identityContext,
    IEmailService emailService) : Endpoint<GetResendInviteRequest>
{
    private readonly DateTime _start = DateTime.UtcNow;

    public override void Configure()
    {
        Get("/users/invites/resend");
        Throttle(3, 60);
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetResendInviteRequest req, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(req.Email);
        if (user == null)
        {
            await this.SendDelayedNoContentAsync(_start, ct);
            return;
        }

        var invite =
            await identityContext.Invitations.FirstOrDefaultAsync(i => i.UserId == user.Id && !i.IsCancelled &&
                                                                       !i.IsRegistered, ct);
        if (invite == null)
        {
            await this.SendDelayedNoContentAsync(_start, ct);
            return;
        }

        user.Email.ShouldNotBeNullOrEmpty();
        var resendResult = invite.RecordResent(DateTime.UtcNow);
        if (resendResult.IsError)
        {
            await this.SendDelayedNoContentAsync(_start, ct);
            return;
        }
        await userManager.SendWelcomeEmail(user, emailService);
        await identityContext.SaveChangesAsync(ct);
        await this.SendDelayedNoContentAsync(_start, ct);
    }
}