using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class DeleteStreamerPendingBackground(
    UserManager<AppUser> userManager,
    DataContext dataContext,
    IS3Adapter s3) : EndpointWithoutRequest
{
    public override void Configure() => Delete("/users/streamers/background/pending");

    public override async Task HandleAsync(CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user?.StreamerId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var background = await dataContext.StreamerBackgrounds
                                          .FirstOrDefaultAsync(candidate => candidate.StreamerId == user.StreamerId.Value, ct);
        var pendingKey = background?.RejectPending();
        if (string.IsNullOrWhiteSpace(pendingKey))
        {
            await Send.NoContentAsync(ct);
            return;
        }

        await dataContext.SaveChangesAsync(ct);
        await s3.DeleteObjectAsync(pendingKey, ct);
        await Send.NoContentAsync(ct);
    }
}
