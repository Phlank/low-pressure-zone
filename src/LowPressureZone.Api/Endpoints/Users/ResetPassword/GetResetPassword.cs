using FastEndpoints;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Emails;
using LowPressureZone.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.ResetPassword;

public class GetPasswordReset(UserManager<AppUser> userManager, IEmailService emailService)
    : Endpoint<GetResetPasswordRequest, GetResetPasswordResponse>
{
    private readonly DateTime _start = DateTime.UtcNow;

    public override void Configure()
    {
        Get("/users/resetpassword");
        Throttle(3, 60);
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetResetPasswordRequest req, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(req.Email);
        if (user == null)
        {
            await this.SendDelayedNoContentAsync(_start, ct);
            return;
        }

        if (!await userManager.HasPasswordAsync(user))
        {
            await this.SendDelayedNoContentAsync(_start, ct);
            return;
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var context = new TokenContext
        {
            Email = user.Email!,
            Token = resetToken
        };
        await emailService.SendResetPasswordEmailAsync(user.Email!, user.UserName!, context);
    }
}