using FastEndpoints;
using LowPressureZone.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Logout;

public class GetLogout(SignInManager<AppUser> signInManager) : EndpointWithoutRequest<EmptyResponse>
{
    public override void Configure()
        => Get("/users/logout");

    public override async Task HandleAsync(CancellationToken ct)
    {
        await signInManager.SignOutAsync();
        await Send.NoContentAsync(ct);
    }
}