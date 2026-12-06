using LowPressureZone.Core;
using LowPressureZone.Core.Domain;
using LowPressureZone.Scheduling.Domain.UploadedMediaAggregate;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity.PrerecordedMixEntity;

public class PrerecordedMix : Entity
{
    public Guid UploadedMediaId { get; private init; }
    public UploadedMedia? UploadedMedia { get; private init; }

    public HourlySlot? Slot { get; private init; }

    // EF Core constructor
    private PrerecordedMix()
    {
    }

    public static DomainResult<PrerecordedMix> Create(Guid uploadedMediaId)
    {
        var prerecordedMix = new PrerecordedMix
        {
            UploadedMediaId = uploadedMediaId,
        };

        return Rule.ApplyIntoResult(prerecordedMix);
    }
    
    public DomainResult<NoValue> Cleanup()
    {
        UploadedMedia = null;
        return Rule.ApplyIntoResult(NoValue.Value);
    }

    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PrerecordedMix>().Property(mix => mix.Id).ValueGeneratedNever();
        
        modelBuilder.Entity<PrerecordedMix>().HasOne(mix => mix.UploadedMedia).WithOne()
                    .HasForeignKey<PrerecordedMix>(mix => mix.UploadedMediaId)
                    .ExcludeForeignKeyFromMigrations();
        modelBuilder.Entity<PrerecordedMix>().Navigation(mix => mix.UploadedMedia).AutoInclude();
    }
}