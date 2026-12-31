using System.ComponentModel.DataAnnotations;
using LowPressureZone.Core;
using LowPressureZone.Core.Domain;
using LowPressureZone.Content.Domain.ApprovalAggregate.Rules;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Content.Domain.ApprovalAggregate;

public enum ApprovalType
{
    StreamerBackground
}

public enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected,
    Cancelled
}

public sealed class Approval : Entity
{
    public ApprovalType Type { get; private init; }
    public Guid SubjectId { get; private init; }
    public ApprovalStatus Status { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private init; }
    public Guid? SubmittedById { get; private init; }

    [MaxLength(256)]
    public string? SubjectName { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }
    public Guid? ResolvedById { get; private set; }

    [MaxLength(256)]
    public string? ResolvedByName { get; private set; }

    private Approval() { }

    public static DomainResult<Approval> Create(ApprovalType type, Guid subjectId, Guid submittedById,
                                                 string? subjectName)
        => Rule.ApplyIntoResult(new Approval
        {
            Type = type,
            SubjectId = subjectId,
            SubmittedById = submittedById,
            SubjectName = subjectName,
            SubmittedAt = DateTimeOffset.UtcNow
        }, new ApprovalSubjectMustBeValidRule(type, subjectId),
           new ApprovalActorMustBeValidRule(submittedById, subjectName));

    public DomainResult<NoValue> Resolve(ApprovalStatus status, Guid actorId, string? actorName, string? subjectName)
    {
        var result = Rule.ApplyIntoEmptyResult(new ApprovalMustBePendingRule(this),
                                               new ApprovalResolutionMustBeValidRule(status),
                                               new ApprovalActorMustBeValidRule(actorId, actorName));
        if (result.IsError) return result;

        Status = status;
        ResolvedAt = DateTimeOffset.UtcNow;
        ResolvedById = actorId;
        ResolvedByName = actorName;
        SubjectName ??= subjectName;
        return result;
    }

    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Approval>(entity =>
        {
            entity.HasKey(approval => approval.Id);
            entity.Property(approval => approval.Status).IsConcurrencyToken();
            entity.HasIndex(approval => new { approval.Type, approval.SubjectId })
                  .IsUnique()
                  .HasFilter("\"Status\" = 0");
        });
    }
}
