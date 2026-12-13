using System.Diagnostics;
using FastEndpoints;
using FluentValidation.Results;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Api.Permissions;
using LowPressureZone.Api.Services.Files;
using LowPressureZone.Core.Domain;
using LowPressureZone.Data;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate.HourlySlotEntity;
using LowPressureZone.Identity.Constants;
using LowPressureZone.Identity.Extensions;
using LowPressureZone.Infrastructure.Audio;
using LowPressureZone.Scheduling.Domain.UploadedMediaAggregate;
using Microsoft.EntityFrameworkCore;

namespace LowPressureZone.Api.Endpoints.Schedules.HourlySlots;

public class PostHourlySlot(
    DataContext dataContext,
    SchedulePermissions schedulePermissions,
    PerformerPermissions performerPermissions,
    IMixUploadStore mixStore,
    PrerecordedMixFileProcessor mixProcessor,
    ILogger<PostHourlySlot> logger) : Endpoint<HourlySlotRequest>
{
    public override void Configure()
    {
        Post("/schedules/{id}/hourlySlots");
        AllowFormData();
        AllowFileUploads();
        Description(b => b.Produces(201));
        Roles(RoleNames.AllRoles);
    }

    public override async Task HandleAsync(HourlySlotRequest request, CancellationToken ct)
    {
        var id = Route<Guid>("id");

        var schedule = await dataContext.Schedules
                                        .Where(schedule => schedule.Id == id)
                                        .FirstOrDefaultAsync(ct);

        if (schedule is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (!schedulePermissions.IsAddingHourlySlotsAllowed(schedule))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        DomainResult<UploadedMedia>? uploadedMedia = null;
        if (request.UploadId.HasValue)
        {
            uploadedMedia = await GetMediaForSlotAsync(request, ct);
            this.ThrowIfDomainErrors(uploadedMedia);
            dataContext.UploadedMedia.Add(uploadedMedia.Value);
        }

        var performer = await dataContext.Performers
                                         .Where(performer => performer.Id == request.PerformerId)
                                         .FirstOrDefaultAsync(ct);

        if (performer is null || !performerPermissions.IsHourlySlotLinkAuthorized(performer))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        logger.LogInformation("File processed; persisting slot with prerecorded mix details...");

        var slotResult = HourlySlot.Create(schedule.Id,
                                           request.PerformerId,
                                           request.StartsAt,
                                           request.Duration,
                                           request.Subtitle,
                                           uploadedMedia?.Value.Id,
                                           request.ReminderTime);
        this.ThrowIfDomainErrors(slotResult);

        var addResult = schedule.AddHourlySlot(slotResult.Value);
        this.ThrowIfDomainErrors(addResult);

        await dataContext.SaveChangesAsync(ct);
        await this.PublishEventsAsync([.. slotResult.Events, .. addResult.Events]);

        HttpContext.ExposeLocation();
        await Send.CreatedAtAsync<GetHourlySlotById>(new { ScheduleId = id, slotResult.Value.Id }, cancellation: ct);
    }

    private async Task<DomainResult<UploadedMedia>> GetMediaForSlotAsync(HourlySlotRequest request,
                                                                         CancellationToken ct)
    {
        Debug.Assert(request.UploadId.HasValue);
        var mix = await mixStore.GetCompletedUploadAsync(User.GetIdOrDefault(), request.UploadId.Value, ct);
        if (mix.IsError)
        {
            ThrowError(new ValidationFailure(nameof(request.UploadId), mix.Error));
        }

        var analysisResult = await mixProcessor.AnalyzeAndValidateAsync(mix.Value.FilePath,
                                                                        mix.Value.Length,
                                                                        request.Duration,
                                                                        ct);
        this.ThrowIfDomainErrors(analysisResult);

        var uploadedMedia = UploadedMedia.Create("", "", "");
        return uploadedMedia;
    }
}