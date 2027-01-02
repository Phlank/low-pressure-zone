using FastEndpoints;
using LowPressureZone.Core.Domain;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using LowPressureZone.Content.Domain.StreamerBackgroundAggregate;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LowPressureZone.Content.Application.Commands.Approvals.SubmitBackground;

[RegisterService<ICommandHandler<SubmitBackgroundCommand, DomainResult<ApprovalCommandOutcome>>>(LifeTime.Scoped)]
public sealed class SubmitBackgroundHandler(DataContext dataContext, IS3Adapter s3)
    : ICommandHandler<SubmitBackgroundCommand, DomainResult<ApprovalCommandOutcome>>
{
    public async Task<DomainResult<ApprovalCommandOutcome>> ExecuteAsync(SubmitBackgroundCommand command,
                                                                              CancellationToken ct)
    {
        var background = await dataContext.StreamerBackgrounds
                                          .FirstOrDefaultAsync(candidate => candidate.StreamerId == command.StreamerId, ct);
        if (background?.PendingS3Key is not null)
        {
            await s3.DeleteObjectAsync(command.S3Key, ct);
            return DomainResult.Ok(ApprovalCommandOutcome.Conflict);
        }

        var isNew = background is null;
        if (background is null)
        {
            var createResult = StreamerBackground.Create(command.StreamerId);
            if (createResult.IsError)
            {
                await s3.DeleteObjectAsync(command.S3Key, ct);
                return DomainResult.Err<ApprovalCommandOutcome>(createResult.Errors);
            }

            background = createResult.Value;
        }

        var approval = Approval.Create(ApprovalType.StreamerBackground, background.Id, command.UserId, command.DisplayName);
        if (approval.IsError)
        {
            await s3.DeleteObjectAsync(command.S3Key, ct);
            return DomainResult.Err<ApprovalCommandOutcome>(approval.Errors);
        }

        if (isNew) dataContext.StreamerBackgrounds.Add(background);
        background.SubmitPending(command.S3Key, command.ContentType);
        dataContext.Approvals.Add(approval.Value);
        try
        {
            await dataContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
        {
            await s3.DeleteObjectAsync(command.S3Key, ct);
            if (exception is DbUpdateConcurrencyException
                || exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
                return DomainResult.Ok(ApprovalCommandOutcome.Conflict);
            throw;
        }

        return DomainResult.Ok(ApprovalCommandOutcome.Success);
    }
}
