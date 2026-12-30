using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Identity;
using LowPressureZone.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class GetPendingStreamerBackgrounds(DataContext dataContext, IdentityContext identityContext)
    : EndpointWithoutRequest<IEnumerable<StreamerBackgroundApprovalResponse>>
{
    public override void Configure()
    {
        Get("/users/streamers/background/pending");
        Roles(RoleNames.Admin, RoleNames.Organizer);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var pending = await dataContext.StreamerBackgrounds
                                       .AsNoTracking()
                                       .Where(candidate => candidate.PendingS3Key != null)
                                       .Select(candidate => new StreamerBackgroundApprovalResponse
                                       {
                                           StreamerId = candidate.StreamerId,
                                           ContentType = candidate.PendingContentType!
                                       })
                                       .ToListAsync(ct);

        var streamerIds = pending.Select(background => background.StreamerId).ToArray();
        var users = await identityContext.Users
                                         .AsNoTracking()
                                         .Where(user => user.StreamerId != null && streamerIds.Contains(user.StreamerId.Value))
                                         .Select(user => new { user.StreamerId, user.DisplayName })
                                         .ToListAsync(ct);
        foreach (var background in pending)
            background.DisplayName = users.FirstOrDefault(user => user.StreamerId == background.StreamerId)?.DisplayName;

        await Send.OkAsync(pending, ct);
    }
}
