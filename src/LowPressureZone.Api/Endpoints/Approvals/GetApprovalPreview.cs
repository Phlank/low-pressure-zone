using FastEndpoints;
using LowPressureZone.Data;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Endpoints.Approvals;

public sealed class GetApprovalPreview(DataContext dataContext, IS3Adapter s3) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/approvals/{id:guid}/preview");
        Roles(RoleNames.Admin, RoleNames.Organizer);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id = Route<Guid>("id");
        var background = await dataContext.StreamerBackgrounds.AsNoTracking()
                                          .Where(candidate => dataContext.Approvals.Any(approval =>
                                              approval.Id == id && approval.Status == ApprovalStatus.Pending
                                              && approval.Type == ApprovalType.StreamerBackground
                                              && approval.SubjectId == candidate.Id))
                                          .Select(candidate => new { candidate.PendingS3Key, candidate.PendingContentType })
                                          .FirstOrDefaultAsync(ct);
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
