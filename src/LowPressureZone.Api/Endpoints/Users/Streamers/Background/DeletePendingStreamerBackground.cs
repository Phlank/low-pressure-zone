using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Adapters;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class DeletePendingStreamerBackground(DataContext dataContext, IS3Adapter s3) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/users/streamers/background/pending/{streamerId}");
        Roles(RoleNames.Admin, RoleNames.Organizer);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var streamerId = Route<int>("streamerId");
        var background = await dataContext.StreamerBackgrounds
                                          .FirstOrDefaultAsync(candidate => candidate.StreamerId == streamerId, ct);
        if (background?.PendingS3Key is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var pendingKey = background.RejectPending();
        await dataContext.SaveChangesAsync(ct);
        if (!string.IsNullOrWhiteSpace(pendingKey))
            await s3.DeleteObjectAsync(pendingKey, ct);
        await Send.NoContentAsync(ct);
    }
}
