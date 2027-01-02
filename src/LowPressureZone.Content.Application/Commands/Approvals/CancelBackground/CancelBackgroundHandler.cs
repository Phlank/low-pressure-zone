using FastEndpoints;
using LowPressureZone.Core.Domain;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Content.Application.Commands.Approvals.CancelBackground;

[RegisterService<ICommandHandler<CancelBackgroundCommand, DomainResult<ApprovalCommandOutcome>>>(LifeTime.Scoped)]
public sealed class CancelBackgroundHandler(DataContext dataContext, IS3Adapter s3)
    : ICommandHandler<CancelBackgroundCommand, DomainResult<ApprovalCommandOutcome>>
{
    public async Task<DomainResult<ApprovalCommandOutcome>> ExecuteAsync(CancelBackgroundCommand command,
                                                                              CancellationToken ct)
    {
        var background = await dataContext.StreamerBackgrounds
                                          .FirstOrDefaultAsync(candidate => candidate.StreamerId == command.StreamerId, ct);
        if (background is null) return DomainResult.Ok(ApprovalCommandOutcome.Success);

        var approval = background.PendingS3Key is null ? null : await dataContext.Approvals.FirstOrDefaultAsync(candidate =>
            candidate.Type == ApprovalType.StreamerBackground && candidate.SubjectId == background.Id
                                                             && candidate.Status == ApprovalStatus.Pending, ct);
        if (approval is not null)
        {
            var resolution = approval.Resolve(ApprovalStatus.Cancelled, command.UserId, command.DisplayName, command.DisplayName);
            if (resolution.IsError)
                return DomainResult.Err<ApprovalCommandOutcome>(resolution.Errors);
        }

        var pendingKey = background.RejectPending();
        var approvedKey = command.RemoveApproved ? background.RemoveApproved() : null;
        try
        {
            await dataContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DomainResult.Ok(ApprovalCommandOutcome.Conflict);
        }

        if (!string.IsNullOrWhiteSpace(pendingKey)) await s3.DeleteObjectAsync(pendingKey, ct);
        if (!string.IsNullOrWhiteSpace(approvedKey)) await s3.DeleteObjectAsync(approvedKey, ct);
        return DomainResult.Ok(ApprovalCommandOutcome.Success);
    }
}
