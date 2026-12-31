using LowPressureZone.Content.Domain.NewsAggregate;
using LowPressureZone.Content.Domain.Settings;
using LowPressureZone.Scheduling.Domain.BroadcastAggregate;
using LowPressureZone.Scheduling.Domain.CommunityAggregate;
using LowPressureZone.Scheduling.Domain.CommunityAggregate.RelationshipEntity;
using LowPressureZone.Scheduling.Domain.PerformerAggregate;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.ClashSlotEntity;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity.PrerecordedMixEntity;
using LowPressureZone.Scheduling.Domain.UploadedMediaAggregate;
using LowPressureZone.Content.Domain.StreamerBackgroundAggregate;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Data;

public class DataContext(DbContextOptions<DataContext> options) : DbContext(options)
{
    public DbSet<Broadcast> Broadcasts { get; set; }
    public DbSet<News> News { get; set; }
    public DbSet<Performer> Performers { get; set; }
    public DbSet<UploadedMedia> UploadedMedia { get; set; }
    public DbSet<StreamerBackground> StreamerBackgrounds { get; set; }
    public DbSet<Approval> Approvals { get; set; }
    
    public DbSet<Community> Communities { get; set; }

    public IQueryable<Relationship> Relationships => Set<Relationship>().AsQueryable()
                                                                        .AsNoTracking();

    public DbSet<Schedule> Schedules { get; set; }

    public IQueryable<HourlySlot> HourlySlots => Set<HourlySlot>().AsQueryable()
                                                                  .AsNoTracking();

    public IQueryable<ClashSlot> ClashSlots => Set<ClashSlot>().AsQueryable()
                                                               .AsNoTracking();

    public DbSet<Setting> Settings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        Broadcast.OnModelCreating(modelBuilder);
        
        Community.OnModelCreating(modelBuilder);
        Relationship.OnModelCreating(modelBuilder);
        
        Schedule.OnModelCreating(modelBuilder);
        HourlySlot.OnModelCreating(modelBuilder);
        PrerecordedMix.OnModelCreating(modelBuilder);
        Approval.OnModelCreating(modelBuilder);
        ClashSlot.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Setting>().HasIndex(nameof(Setting.Key)).IsUnique();
        modelBuilder.Entity<StreamerBackground>(entity =>
        {
            entity.HasKey(background => background.Id);
            entity.HasIndex(background => background.StreamerId).IsUnique();
            entity.Property(background => background.PendingS3Key).IsConcurrencyToken();
            entity.Property(background => background.ApprovedS3Key).IsConcurrencyToken();
        });
    }
}