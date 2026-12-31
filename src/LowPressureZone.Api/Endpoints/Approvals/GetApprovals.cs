using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Identity;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Endpoints.Approvals;

public sealed class ApprovalsRequest
{
    [QueryParam]
    public string View { get; set; } = "pending";
}

public sealed class GetApprovals(DataContext dataContext, IdentityContext identityContext)
    : Endpoint<ApprovalsRequest, IEnumerable<ApprovalResponse>>
{
    public override void Configure()
    {
        Get("/approvals");
        Roles(RoleNames.Admin, RoleNames.Organizer);
    }

    public override async Task HandleAsync(ApprovalsRequest req, CancellationToken ct)
    {
        if (req.View is not ("pending" or "history"))
        {
            ThrowError(nameof(req.View), "View must be pending or history.");
            return;
        }

        var pending = req.View == "pending";
        var approvals = await dataContext.Approvals.AsNoTracking()
                                         .Where(approval => (approval.Status == ApprovalStatus.Pending) == pending)
                                         .ToListAsync(ct);
        var unnamedSubjectIds = approvals.Where(approval => approval.SubjectName is null
                                                            && approval.Type == ApprovalType.StreamerBackground)
                                         .Select(approval => approval.SubjectId).ToArray();
        var backgrounds = await dataContext.StreamerBackgrounds.AsNoTracking()
                                           .Where(background => unnamedSubjectIds.Contains(background.Id))
                                           .Select(background => new { background.Id, background.StreamerId })
                                           .ToListAsync(ct);
        var streamerIds = backgrounds.Select(background => background.StreamerId).ToArray();
        var users = await identityContext.Users.AsNoTracking()
                                         .Where(user => user.StreamerId != null && streamerIds.Contains(user.StreamerId.Value))
                                         .Select(user => new { user.StreamerId, user.DisplayName }).ToListAsync(ct);
        var namesBySubject = backgrounds.ToDictionary(background => background.Id,
            background => users.FirstOrDefault(user => user.StreamerId == background.StreamerId)?.DisplayName);
        var response = approvals.OrderByDescending(approval => pending ? approval.SubmittedAt : approval.ResolvedAt)
                                .ThenBy(approval => approval.Id)
                                .Select(approval => new ApprovalResponse
                                {
                                    Id = approval.Id,
                                    Type = approval.Type.ToString(),
                                    Status = approval.Status.ToString(),
                                    SubjectName = approval.SubjectName ?? namesBySubject.GetValueOrDefault(approval.SubjectId),
                                    SubmittedAt = approval.SubmittedAt,
                                    ResolvedAt = approval.ResolvedAt,
                                    ResolvedByName = approval.ResolvedByName,
                                    CanPreview = approval.Status == ApprovalStatus.Pending
                                                 && approval.Type == ApprovalType.StreamerBackground
                                });
        await Send.OkAsync(response, ct);
    }
}
