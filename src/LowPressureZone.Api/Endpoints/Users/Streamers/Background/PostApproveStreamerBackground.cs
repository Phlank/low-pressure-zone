using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Adapters;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class PostApproveStreamerBackground(DataContext dataContext, IS3Adapter s3) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/users/streamers/background/pending/{streamerId}/approve");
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

        var previousApprovedKey = background.ApprovePending();
        await dataContext.SaveChangesAsync(ct);
        if (!string.IsNullOrWhiteSpace(previousApprovedKey))
            await s3.DeleteObjectAsync(previousApprovedKey, ct);
        await Send.NoContentAsync(ct);
    }
}
