using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Adapters;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class GetPendingStreamerBackground(DataContext dataContext, IS3Adapter s3)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/users/streamers/background/pending/{streamerId}");
        Roles(RoleNames.Admin, RoleNames.Organizer);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var streamerId = Route<int>("streamerId");
        var background = await dataContext.StreamerBackgrounds
                                          .AsNoTracking()
                                          .FirstOrDefaultAsync(candidate => candidate.StreamerId == streamerId, ct);
        if (background?.PendingS3Key is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        using var response = await s3.GetObjectAsync(background.PendingS3Key, ct);
        HttpContext.Response.ContentType = background.PendingContentType ?? "application/octet-stream";
        HttpContext.Response.Headers.CacheControl = "no-store";
        await response.ResponseStream.CopyToAsync(HttpContext.Response.Body, ct);
    }
}
