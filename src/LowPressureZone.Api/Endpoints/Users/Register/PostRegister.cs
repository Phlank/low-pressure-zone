using System.Text.Json;
using FastEndpoints;
using FluentEmail.Core;
using FluentValidation.Results;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Api.Constants;
using LowPressureZone.Api.Constants.Errors;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Api.Utilities;
using LowPressureZone.Identity;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Emails;
using LowPressureZone.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Register;

public class PostRegister(
    UserManager<AppUser> userManager,
    IdentityContext identityContext,
    IAzuraCastClient radioClient,
    IEmailService emailService) : Endpoint<RegisterRequest>
{
    private readonly DateTime _requestTime = DateTime.UtcNow;

    public override void Configure()
    {
        Post("/users/register");
        Throttle(5, 60);
        AllowAnonymous();
    }

    public override async Task HandleAsync(RegisterRequest req, CancellationToken ct)
    {
        TokenContext? context = null;
        try
        {
            context = TokenContext.Decode(req.Context);
            if (context is null)
            {
                await this.SendDelayedForbiddenAsync(_requestTime, ct);
                return;
            }
        }
        catch (JsonException)
        {
            await this.SendDelayedForbiddenAsync(_requestTime, ct);
            return;
        }
        catch (FormatException)
        {
            await this.SendDelayedForbiddenAsync(_requestTime, ct);
            return;
        }

        var user = await userManager.FindByEmailAsync(context.Email);
        if (user == null)
        {
            await this.SendDelayedForbiddenAsync(_requestTime, ct);
            return;
        }

        var invitation = await identityContext.Invitations.FirstOrDefaultAsync(i => i.UserId == user.Id, ct);
        if (invitation == null || invitation.IsRegistered || invitation.IsCancelled)
        {
            await this.SendDelayedForbiddenAsync(_requestTime, ct);
            return;
        }

        var normalizedRequestUsername = req.Username.ToUpperInvariant();
        var isUsernameInUse =
            await identityContext.Users.AnyAsync(u => u.NormalizedUserName == normalizedRequestUsername, ct);
        if (isUsernameInUse) ThrowError(new ValidationFailure(nameof(req.Username), Errors.Unique));

        var isValidToken =
            await userManager.VerifyUserTokenAsync(user, TokenProviders.Default, TokenPurposes.Invite, context.Token);
        if (!isValidToken)
        {
            await TaskUtilities.DelaySensitiveResponse(_requestTime);
            ThrowError(new ValidationFailure(null, Errors.ExpiredToken));
        }

        var setUsernameResult = await userManager.SetUserNameAsync(user, req.Username);
        setUsernameResult.Errors.Select(e => e.Description).ForEach(message =>
        {
            AddError(new ValidationFailure(nameof(
                                               req
                                                   .Username),
                                           message));
        });
        ThrowIfAnyErrors();

        var addPasswordResult = await userManager.AddPasswordAsync(user, req.Password);
        addPasswordResult.Errors.Select(e => e.Description).ForEach(message =>
        {
            AddError(new ValidationFailure(nameof(
                                               req
                                                   .Password),
                                           message));
        });
        ThrowIfAnyErrors();

        user.EmailConfirmed = true;
        var displayNameResult = user.ChangeDisplayName(req.DisplayName);
        foreach (var failure in displayNameResult.Failures) AddError(failure);
        ThrowIfAnyErrors();
        user.TwoFactorEnabled = true;
        user.LockoutEnabled = false;
        await userManager.UpdateAsync(user);

        var createStreamerResult = await userManager.LinkToNewStreamer(user, radioClient);
        if (!createStreamerResult.IsSuccess)
            await emailService.SendAdminMessageAsync($"Failure to create streamer for new user: {createStreamerResult.Error}",
                                                "Streamer creation failed");

        var registrationResult = invitation.MarkRegistered(DateTime.UtcNow);
        if (registrationResult.IsError)
        {
            await this.SendDelayedForbiddenAsync(_requestTime, ct);
            return;
        }
        await identityContext.SaveChangesAsync(ct);

        await Send.NoContentAsync(ct);
    }
}