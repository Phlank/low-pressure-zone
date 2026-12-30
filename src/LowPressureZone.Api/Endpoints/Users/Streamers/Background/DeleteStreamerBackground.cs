using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class DeleteStreamerBackground(
    UserManager<AppUser> userManager,
    DataContext dataContext,
    IS3Adapter s3) : EndpointWithoutRequest
{
    public override void Configure() => Delete("/users/streamers/background");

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
        if (background is null)
        {
            await Send.NoContentAsync(ct);
            return;
        }

        var approvedKey = background.RemoveApproved();
        var pendingKey = background.RejectPending();
        await dataContext.SaveChangesAsync(ct);

        if (!string.IsNullOrWhiteSpace(approvedKey))
            await s3.DeleteObjectAsync(approvedKey, ct);
        if (!string.IsNullOrWhiteSpace(pendingKey))
            await s3.DeleteObjectAsync(pendingKey, ct);

        await Send.NoContentAsync(ct);
    }
}
