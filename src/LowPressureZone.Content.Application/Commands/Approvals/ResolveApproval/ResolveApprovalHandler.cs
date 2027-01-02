using FastEndpoints;
using LowPressureZone.Core.Domain;
using LowPressureZone.Data;
using LowPressureZone.Identity;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Content.Application.Commands.Approvals.ResolveApproval;

[RegisterService<ICommandHandler<ResolveApprovalCommand, DomainResult<ApprovalCommandOutcome>>>(LifeTime.Scoped)]
public sealed class ResolveApprovalHandler(DataContext dataContext, IdentityContext identityContext, IS3Adapter s3)
    : ICommandHandler<ResolveApprovalCommand, DomainResult<ApprovalCommandOutcome>>
{
    public async Task<DomainResult<ApprovalCommandOutcome>> ExecuteAsync(ResolveApprovalCommand command,
                                                                              CancellationToken ct)
    {
        var approval = await dataContext.Approvals.FirstOrDefaultAsync(candidate => candidate.Id == command.Id, ct);
        if (approval is null) return DomainResult.Ok(ApprovalCommandOutcome.NotFound);
        if (approval.Status != ApprovalStatus.Pending || approval.Type != ApprovalType.StreamerBackground)
            return DomainResult.Ok(ApprovalCommandOutcome.Conflict);

        var background = await dataContext.StreamerBackgrounds
                                          .FirstOrDefaultAsync(candidate => candidate.Id == approval.SubjectId, ct);
        if (background?.PendingS3Key is null) return DomainResult.Ok(ApprovalCommandOutcome.Conflict);

        var subjectName = await identityContext.Users.AsNoTracking()
                                               .Where(user => user.StreamerId == background.StreamerId)
                                               .Select(user => user.DisplayName).FirstOrDefaultAsync(ct);
        var resolution = approval.Resolve(command.Status, command.UserId, command.DisplayName, subjectName);
        if (resolution.IsError)
            return DomainResult.Err<ApprovalCommandOutcome>(resolution.Errors);

        var keyToDelete = command.Status == ApprovalStatus.Approved ? background.ApprovePending() : background.RejectPending();
        try
        {
            await dataContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DomainResult.Ok(ApprovalCommandOutcome.Conflict);
        }

        if (!string.IsNullOrWhiteSpace(keyToDelete)) await s3.DeleteObjectAsync(keyToDelete, ct);
        return DomainResult.Ok(ApprovalCommandOutcome.Success);
    }
}
