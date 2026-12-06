using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.Core.Application;
using LowPressureZone.Data;
using LowPressureZone.Scheduling.Application.Commands.UploadedMedia.CleanupUploadedMedia;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Services.NightlyTasks;

[RegisterService<NightlyPrerecordedMixCleanupModule>(LifeTime.Singleton)]
public class NightlyPrerecordedMixCleanupModule(IServiceScopeFactory scopeFactory)
{
    public async Task CleanupOldPrerecordedMixesAsync()
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var cleanupHandler = scope.ServiceProvider.GetRequiredService<ICommandHandler<CleanupUploadedMedia, ApplicationResult<NoValue>>>();
        var dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
        var expiredSlots = await dataContext.HourlySlots
                                            .Where(s => s.PrerecordedMix != null &&
                                                        s.PrerecordedMix.UploadedMedia != null &&
                                                        s.PrerecordedMix.UploadedMedia.AzuraCastMediaId != null &&
                                                        s.TimeRange.EndsAt < DateTimeOffset.UtcNow).ToListAsync();
        var mediaIds = expiredSlots.Select(s => s.PrerecordedMix!.UploadedMediaId).ToList();
        foreach (var mediaId in mediaIds)
        {
            var command = new CleanupUploadedMedia(mediaId);
            await cleanupHandler.ExecuteAsync(command, CancellationToken.None);
        }
    }
}