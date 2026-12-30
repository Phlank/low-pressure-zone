using LowPressureZone.Core;
using LowPressureZone.Core.Domain;
using LowPressureZone.Identity.Domain.InvitationAggregate.Rules;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Identity.Domain.InvitationAggregate;

public sealed class Invitation<TKey, TUser> where TUser : class
{
    public Guid Id { get; private init; }
    public TKey UserId { get; private init; } = default!;
    public TUser? User { get; private init; }
    public DateTime InvitationDate { get; private init; }
    public DateTime LastSentDate { get; private set; }
    public bool IsRegistered { get; private set; }
    public DateTime? RegistrationDate { get; private set; }
    public bool IsCancelled { get; private init; }
    public DateTime? CancellationDate { get; private init; }

    private Invitation() { }

    public static Invitation<TKey, TUser> Create(TKey userId, DateTime timestamp, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        UserId = userId,
        InvitationDate = timestamp,
        LastSentDate = timestamp
    };

    public DomainResult<NoValue> RecordResent(DateTime timestamp)
    {
        var result = Rule.ApplyIntoEmptyResult(new InvitationMustBeActiveRule(IsRegistered, IsCancelled));
        if (result.IsSuccess) LastSentDate = timestamp;
        return result;
    }

    public DomainResult<NoValue> MarkRegistered(DateTime timestamp)
    {
        var result = Rule.ApplyIntoEmptyResult(new InvitationMustBeActiveRule(IsRegistered, IsCancelled));
        if (result.IsSuccess)
        {
            IsRegistered = true;
            RegistrationDate = timestamp;
        }
        return result;
    }
}

public static class Invitation
{
    public static void OnModelCreated(ModelBuilder modelBuilder) => modelBuilder.Entity<Invitation<Guid, AppUserAggregate.AppUser>>()
                                                                                .Property(e => e.Id)
                                                                                .ValueGeneratedNever();
}