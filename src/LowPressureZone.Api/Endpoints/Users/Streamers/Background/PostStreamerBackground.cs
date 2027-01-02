using FastEndpoints;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Api.Services.Files;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using LowPressureZone.Content.Application.Commands.Approvals;
using LowPressureZone.Content.Application.Commands.Approvals.SubmitBackground;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class PostStreamerBackground(
    UserManager<AppUser> userManager,
    DataContext dataContext,
    FormFileSaver fileSaver,
    StreamerBackgroundImageValidator imageValidator,
    IS3Adapter s3) : Endpoint<StreamerBackgroundRequest>
{
    public override void Configure()
    {
        Post("/users/streamers/background");
        AllowFormData();
        AllowFileUploads();
    }

    public override async Task HandleAsync(StreamerBackgroundRequest req, CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user?.StreamerId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        if (req.File is null)
        {
            ThrowError("File", "An image file is required.");
            return;
        }

        if (req.File.Length > StreamerBackgroundImageValidator.MaxFileSize)
        {
            ThrowError(nameof(req.File), "Image must be no larger than 10 MB.");
            return;
        }

        var contentType = req.File.ContentType.ToLowerInvariant();
        var saveResult = await fileSaver.SaveFormFileAsync(req.File, ct);
        if (saveResult.IsError)
        {
            ThrowError(saveResult.Error);
            return;
        }

        var tempPath = saveResult.Value;
        try
        {
            var validationError = await imageValidator.ValidateAsync(contentType, req.File.Length, tempPath, ct);
            if (validationError is not null)
            {
                ThrowError(validationError);
                return;
            }

            var background = await dataContext.StreamerBackgrounds
                                              .FirstOrDefaultAsync(candidate => candidate.StreamerId == user.StreamerId.Value, ct);
            if (background?.PendingS3Key is not null)
            {
                ThrowError("A background image is already awaiting approval.", 409);
                return;
            }

            var extension = contentType switch
            {
                "image/jpeg" => "jpg",
                "image/png" => "png",
                "image/webp" => "webp",
                _ => throw new InvalidOperationException("Validated content type was not supported.")
            };
            var pendingKey = $"streamer-backgrounds/{user.StreamerId.Value}/pending/{Guid.NewGuid():N}.{extension}";
            var uploadResult = await s3.PutObjectAsync(tempPath, pendingKey, contentType, ct);
            if (uploadResult.HttpStatusCode != System.Net.HttpStatusCode.OK)
            {
                ThrowError("Could not upload background image.", 500);
                return;
            }

            var submission = await new SubmitBackgroundCommand(user.StreamerId.Value, user.Id, user.DisplayName,
                                                                  pendingKey, contentType).ExecuteAsync(ct);
            this.ThrowIfDomainErrors(submission);
            if (submission.Value == ApprovalCommandOutcome.Conflict)
            {
                ThrowError("A background image is already awaiting approval or changed while submitting.", 409);
                return;
            }

            await Send.NoContentAsync(ct);
        }
        finally
        {
            await fileSaver.DeleteFileAsync(tempPath);
        }
    }
}
