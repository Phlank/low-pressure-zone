using LowPressureZone.Adapter.AzuraCast.ApiSchema;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Api.Constants;
using LowPressureZone.Core;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Emails;
using LowPressureZone.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;
using Results = LowPressureZone.Core.Results;

namespace LowPressureZone.Api.Extensions;

public static class UserManagerExtensions
{
    private static string NewStreamerPassword => PasswordGenerator.Generate(15);

    public static async Task SendWelcomeEmail(
        this UserManager<AppUser> userManager,
        AppUser user,
        IEmailService emailService)
    {
        var inviteToken = await userManager.GenerateUserTokenAsync(user, TokenProviders.Default, TokenPurposes.Invite);
        var tokenContext = new TokenContext
        {
            Email = user.Email!,
            Token = inviteToken
        };
        await emailService.SendInviteEmailAsync(user.Email!, tokenContext);
    }

    public static async Task<Result<string, string>> LinkToNewStreamer(
        this UserManager<AppUser> userManager,
        AppUser user,
        IAzuraCastClient client)
    {
        var displayName = user.DisplayName;
        var username = user.UserName;
        var password = Guid.NewGuid().ToString().Replace("-", "");

        if (user.StreamerId != null) return Results.Err<string, string>("User already linked to streamer");

        var createResult = await client.PostStreamerAsync(username!, password, displayName);
        if (!createResult.IsSuccess)
            return
                Results.Err<string, string>($"Unable to create streamer for user: ${createResult.Error.ReasonPhrase ?? "No reason given by AzuraCast"}");

        user.LinkStreamer(createResult.Value);
        await userManager.UpdateAsync(user);
        return Results.Ok<string, string>(password);
    }

    public static async Task<Result<bool, string>> LinkToExistingStreamer(
        this UserManager<AppUser> userManager,
        AppUser user,
        IAzuraCastClient client)
    {
        var streamersResult = await client.GetStreamersAsync();
        if (!streamersResult.IsSuccess) return Results.Err<bool, string>("Unable to get streamers");

        var match = streamersResult.Value.FirstOrDefault(streamer => streamer.StreamerUsername == user.UserName);
        if (match is null) return Results.Err<bool, string>("No streamer found with matching username");

        user.LinkStreamer(match.Id);
        await userManager.UpdateAsync(user);
        return Results.Ok<bool, string>(true);
    }

    public static async Task<Result<string, string>> GenerateStreamerPassword(
        this UserManager<AppUser> _,
        AppUser user,
        IAzuraCastClient client)
    {
        if (user.StreamerId is null) return Results.Err<string, string>("User does not have linked streamer");

        var getStreamerResult = await client.GetStreamerAsync(user.StreamerId.Value);
        if (!getStreamerResult.IsSuccess)
            return Results.Err<string, string>($"Unable to get streamer: {getStreamerResult.Error.ReasonPhrase}");

        var streamer = getStreamerResult.Value;
        streamer.StreamerPassword = NewStreamerPassword;
        var updateStreamerResult = await client.PutStreamerAsync(streamer);
        if (updateStreamerResult.IsSuccess) return Results.Ok<string, string>(streamer.StreamerPassword);

        return
            Results.Err<string, string>($"Unable to save streamer password: {updateStreamerResult.Error.ReasonPhrase}");
    }

    public static async Task<Result<StationStreamer, string>> GetStreamerAsync(
        this UserManager<AppUser> _,
        AppUser user,
        IAzuraCastClient client)
    {
        if (!user.StreamerId.HasValue)
            return Results.Err<StationStreamer, string>("User is not linked to streamer");

        var getStreamerResult = await client.GetStreamerAsync(user.StreamerId.Value);
        if (!getStreamerResult.IsSuccess)
            return
                Results.Err<StationStreamer, string>($"Unable to get streamer: {getStreamerResult.Error.ReasonPhrase}");

        return Results.Ok<StationStreamer, string>(getStreamerResult.Value);
    }
}