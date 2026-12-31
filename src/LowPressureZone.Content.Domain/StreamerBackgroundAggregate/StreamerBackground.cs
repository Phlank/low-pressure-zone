using System.ComponentModel.DataAnnotations;
using LowPressureZone.Core;
using LowPressureZone.Core.Domain;
using LowPressureZone.Content.Domain.StreamerBackgroundAggregate.Rules;

namespace LowPressureZone.Content.Domain.StreamerBackgroundAggregate;

public sealed class StreamerBackground : Entity
{
    public int StreamerId { get; private init; }

    [MaxLength(512)]
    public string? ApprovedS3Key { get; private set; }

    [MaxLength(128)]
    public string? ApprovedContentType { get; private set; }

    [MaxLength(512)]
    public string? PendingS3Key { get; private set; }

    [MaxLength(128)]
    public string? PendingContentType { get; private set; }

    private StreamerBackground() { }

    public static DomainResult<StreamerBackground> Create(int streamerId) =>
        Rule.ApplyIntoResult(new StreamerBackground { StreamerId = streamerId },
                             new StreamerIdMustBePositiveRule(streamerId));

    public void SubmitPending(string s3Key, string contentType)
    {
        PendingS3Key = s3Key;
        PendingContentType = contentType;
    }

    public string? ApprovePending()
    {
        if (PendingS3Key is null || PendingContentType is null) return null;
        var previousApprovedKey = ApprovedS3Key;
        ApprovedS3Key = PendingS3Key;
        ApprovedContentType = PendingContentType;
        PendingS3Key = null;
        PendingContentType = null;
        return previousApprovedKey;
    }

    public string? RejectPending()
    {
        var key = PendingS3Key;
        PendingS3Key = null;
        PendingContentType = null;
        return key;
    }

    public string? RemoveApproved()
    {
        var key = ApprovedS3Key;
        ApprovedS3Key = null;
        ApprovedContentType = null;
        return key;
    }
}
