using System.Diagnostics;
using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Resolvers;
using LowPressureZone.Api.Services.AzuraCast;
using LowPressureZone.Api.Services.Files;
using LowPressureZone.Core.Domain;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Infrastructure.Audio;
using LowPressureZone.Infrastructure.Events;
using LowPressureZone.Infrastructure.Http;
using LowPressureZone.Infrastructure.Resolvers;
using LowPressureZone.Scheduling.Domain.ScheduleAggregate;
using LowPressureZone.Scheduling.Domain.UploadedMediaAggregate;
using Wolverine;

namespace LowPressureZone.Api.Endpoints.Schedules.HourlySlots;

[RegisterService<HourlySlotPrerecordedMixHandler>(LifeTime.Scoped)]
public class HourlySlotPrerecordedMixHandler(
    FormFileSaver fileSaver,
    PrerecordedMixFileProcessor fileProcessor,
    IAzuraCastMediaPathResolver pathResolver,
    IS3Adapter s3,
    IMessageBus messageBus)
{
    public async Task<DomainResult<UploadedMedia>> ValidateAndUploadMixFile(
        HourlySlotRequest request,
        string performerName,
        Schedule schedule,
        CancellationToken ct)
    {
        Debug.Assert(request.File is not null);

        var saveResult = await fileSaver.SaveFormFileAsync(request.File, ct);
        if (saveResult.IsError)
            return DomainResult.Err<UploadedMedia>(new RuleError(saveResult.Error, nameof(request.File)));

        var savedFilePath = saveResult.Value;
        string localFilePath;
        try
        {
            var analysisResult = await fileProcessor.AnalyzeAndValidateAsync(savedFilePath,
                                                                             request.File.Length,
                                                                             request.Duration,
                                                                             ct);
            if (analysisResult.IsError)
                return analysisResult.Switch<UploadedMedia>();

            var processResult = await fileProcessor.ConvertToMp3Async(savedFilePath, ct);
            if (processResult.IsError)
                return processResult.Switch<UploadedMedia>();

            localFilePath = processResult.Value;
        }
        finally
        {
            _ = await fileSaver.DeleteFileAsync(savedFilePath);
        }

        try
        {
            var uploadFileName = MediaFileNameResolver.Resolve(request.StartsAt, performerName, request.Subtitle);
            var uploadFilePath = pathResolver.ResolveFilePath(AzuraCastMediaDirectory.Prerecords, uploadFileName);
            var uploadResult = await s3.PutObjectAsync(localFilePath, uploadFilePath, ct);
            File.Delete(localFilePath);
            if (uploadResult.HttpStatusCode.IsError())
            {
                await messageBus.PublishAsync(new NotifiableCircumstanceOccurred(nameof(ValidateAndUploadMixFile),
                                                                                $"Upload failed with status code {uploadResult.HttpStatusCode}"));
                return DomainResult.Err<UploadedMedia>(new RuleError("Upload to external provider failed",
                                                                     nameof(request.File)));
            }

            var uploadedMediaResult = UploadedMedia.Create(uploadFileName, uploadFilePath);
            return uploadedMediaResult;
        }
        catch (Exception ex)
        {
            await messageBus.PublishAsync(new NotifiableCircumstanceOccurred(nameof(ValidateAndUploadMixFile), null, ex));
            throw;
        }
    }
}