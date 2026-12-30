using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Core;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Configuration.Streaming;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;
using Results = LowPressureZone.Core.Results;

namespace LowPressureZone.Api.Services.StreamConnectionInfo;

[RegisterService<StreamingInfoService>(LifeTime.Scoped)]
public sealed class StreamingInfoService(
    IOptions<StreamingConfiguration> streamOptions,
    IHttpContextAccessor httpContextAccessor,
    UserManager<AppUser> userManager,
    IAzuraCastClient azuraCastClient)
{
    private readonly AzuraCastStreamConfiguration _liveConfiguration =
        streamOptions.Value.Live;

    private readonly IcecastStreamConfiguration _testConfiguration =
        streamOptions.Value.Test;

    public async Task<Result<StreamingInfo, string>> GetInfoAsync()
    {
        var liveResult = await GetAzuracastInfoAsync(_liveConfiguration);
        if (!liveResult.IsSuccess)
            return Results.Err<StreamingInfo, string>(liveResult.Error);

        var test = GetIcecastInfo(_testConfiguration);
        return Results.Ok<StreamingInfo, string>(new StreamingInfo
        {
            Live = liveResult.Value,
            Test = test
        });
    }

    private async Task<Result<AzuraCastStreamingInfo, string>> GetAzuracastInfoAsync(
        AzuraCastStreamConfiguration configuration)
    {
        var claimsPrincipal = httpContextAccessor.GetAuthenticatedUserOrDefault();
        if (claimsPrincipal is null) return Results.Err<AzuraCastStreamingInfo, string>("User not logged in");

        var user = await userManager.GetUserAsync(claimsPrincipal);
        if (user is null) return Results.Err<AzuraCastStreamingInfo, string>("Could not find user in store");

        var streamerResult = await userManager.GetStreamerAsync(user, azuraCastClient);
        if (!streamerResult.IsSuccess) return Results.Err<AzuraCastStreamingInfo, string>(streamerResult.Error);

        var streamer = streamerResult.Value;
        return Results.Ok<AzuraCastStreamingInfo, string>(new AzuraCastStreamingInfo
        {
            Host = configuration.Host,
            Port = configuration.Port,
            Mount = configuration.Mount,
            Username = streamer.StreamerUsername,
            DisplayName = streamer.DisplayName ?? streamer.StreamerUsername
        });
    }

    private static IcecastStreamingInfo GetIcecastInfo(IcecastStreamConfiguration configuration) =>
        new()
        {
            Host = configuration.Host,
            Port = configuration.Port,
            Mount = configuration.Mount,
            Username = configuration.Username,
            Password = configuration.Password
        };
}