using FastEndpoints;
using LowPressureZone.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class GetStreamerBackgroundStatus(UserManager<AppUser> userManager, DataContext dataContext)
    : EndpointWithoutRequest<StreamerBackgroundStatusResponse>
{
    public override void Configure() => Get("/users/streamers/background");

    public override async Task HandleAsync(CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user?.StreamerId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var background = await dataContext.StreamerBackgrounds
                                          .AsNoTracking()
                                          .FirstOrDefaultAsync(candidate => candidate.StreamerId == user.StreamerId.Value, ct);
        await Send.OkAsync(new StreamerBackgroundStatusResponse
                           {
                               HasApprovedBackground = background?.ApprovedS3Key is not null,
                               HasPendingBackground = background?.PendingS3Key is not null
                           },
                           ct);
    }
}
