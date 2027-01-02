using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using LowPressureZone.Api.Endpoints.Users.Streamers.Background;
using LowPressureZone.Api.Endpoints.Approvals;
using LowPressureZone.Api.IntegrationTests.Infrastructure;
using LowPressureZone.Core.Domain;
using LowPressureZone.Data;
using LowPressureZone.Content.Domain.StreamerBackgroundAggregate;
using LowPressureZone.Content.Domain.ApprovalAggregate;

namespace LowPressureZone.Api.IntegrationTests.Users.Streamers.Background;

public sealed class StreamerBackgroundTests(ApiFixture app) : ApiTestBase(app)
{
    [Fact]
    public void Create_rejects_non_positive_streamer_ids()
    {
        StreamerBackground.Create(0).Errors.ShouldContain(
            new RuleError("Must be greater than zero.", nameof(StreamerBackground.StreamerId)));
        StreamerBackground.Create(-1).IsError.ShouldBeTrue();
        StreamerBackground.Create(1).Value.StreamerId.ShouldBe(1);
    }

    [Fact]
    public async Task Pending_backgrounds_include_linked_user_display_names()
    {
        const int streamerId = 32;
        var streamer = await App.CreateUserAsync("streamer", streamerId);
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        await using (var scope = App.Services.CreateAsyncScope())
        {
            var identityContext = scope.ServiceProvider.GetRequiredService<LowPressureZone.Identity.IdentityContext>();
            var user = await identityContext.Users.FindAsync([streamer.Id], TestContext.Current.CancellationToken);
            user.ShouldNotBeNull();
            user.ChangeDisplayName("A different display name");
            await identityContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            var dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
            var background = StreamerBackground.Create(streamerId).Value;
            background.SubmitPending("pending.jpg", "image/jpeg");
            var unlinkedBackground = StreamerBackground.Create(33).Value;
            unlinkedBackground.SubmitPending("unlinked.png", "image/png");
            var approvedBackground = StreamerBackground.Create(34).Value;
            approvedBackground.SubmitPending("approved.jpg", "image/jpeg");
            approvedBackground.ApprovePending();
            dataContext.StreamerBackgrounds.AddRange(background, unlinkedBackground, approvedBackground);
            dataContext.Approvals.AddRange(
                Approval.Create(ApprovalType.StreamerBackground, background.Id, streamer.Id, null).Value,
                Approval.Create(ApprovalType.StreamerBackground, unlinkedBackground.Id, streamer.Id, null).Value);
            await dataContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var response = await App.CreateClientFor(admin)
                                .GetAsync("/api/approvals", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var pending = await response.Content.ReadFromJsonAsync<List<ApprovalResponse>>(
            TestContext.Current.CancellationToken);
        pending.ShouldNotBeNull();
        pending.Count.ShouldBe(2);
        pending.Count(background => background.SubjectName == "A different display name").ShouldBe(1);
        pending.Count(background => background.SubjectName is null).ShouldBe(1);
    }

    [Fact]
    public async Task Linked_streamer_can_upload_a_valid_image_for_approval()
    {
        const int streamerId = 29;
        var user = await App.CreateUserAsync("streamer", streamerId);
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var imageBytes = await File.ReadAllBytesAsync(
            Path.GetFullPath("../../../../low-pressure-zone-client/public/bg-invert.jpg", AppContext.BaseDirectory),
            TestContext.Current.CancellationToken);
        using var content = CreateMultipartImage(imageBytes);

        var response = await App.CreateClientFor(user)
                                .PostAsync("/api/users/streamers/background", content, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var replacement = CreateMultipartImage(imageBytes);
        var replacementResponse = await App.CreateClientFor(user)
                                           .PostAsync("/api/users/streamers/background",
                                                      replacement,
                                                      TestContext.Current.CancellationToken);
        replacementResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        A.CallTo(() => App.S3.PutObjectAsync(
                      A<Amazon.S3.Model.PutObjectRequest>.That.Matches(request =>
                          request.Key.StartsWith($"streamer-backgrounds/{streamerId}/pending/", StringComparison.Ordinal)
                          && request.ContentType == "image/jpeg"),
                      A<CancellationToken>._))
         .MustHaveHappenedOnceExactly();

        var statusResponse = await App.CreateClientFor(user)
                                      .GetAsync("/api/users/streamers/background", TestContext.Current.CancellationToken);
        var status = await statusResponse.Content.ReadFromJsonAsync<StreamerBackgroundStatusResponse>(
            TestContext.Current.CancellationToken);
        status.ShouldNotBeNull();
        status.HasApprovedBackground.ShouldBeFalse();
        status.HasPendingBackground.ShouldBeTrue();

        var pendingResponse = await App.CreateClientFor(admin)
                                       .GetAsync("/api/approvals", TestContext.Current.CancellationToken);
        pendingResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var pendingJson = JsonDocument.Parse(
            await pendingResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var pending = pendingJson.RootElement.EnumerateArray().Single();
        pending.GetProperty("type").GetString().ShouldBe("StreamerBackground");
        pending.GetProperty("subjectName").GetString().ShouldBe("streamer");
        pending.GetProperty("id").GetGuid().ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task Admin_approval_promotes_pending_image_and_preserves_approved_state()
    {
        const int streamerId = 31;
        var streamer = await App.CreateUserAsync("streamer", streamerId);
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        Guid approvalId;
        await using (var scope = App.Services.CreateAsyncScope())
        {
            var dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
            var background = StreamerBackground.Create(streamerId).Value;
            background.SubmitPending("streamer-backgrounds/31/approved/old.jpg", "image/jpeg");
            background.ApprovePending();
            background.SubmitPending("streamer-backgrounds/31/pending/test.jpg", "image/jpeg");
            dataContext.StreamerBackgrounds.Add(background);
            var approval = Approval.Create(ApprovalType.StreamerBackground, background.Id, streamer.Id, "streamer").Value;
            approvalId = approval.Id;
            dataContext.Approvals.Add(approval);
            await dataContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var response = await App.CreateClientFor(admin)
                                .PostAsync($"/api/approvals/{approvalId}/approve",
                                           null,
                                           TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var statusResponse = await App.CreateClientFor(streamer)
                                      .GetAsync("/api/users/streamers/background", TestContext.Current.CancellationToken);
        var status = await statusResponse.Content.ReadFromJsonAsync<StreamerBackgroundStatusResponse>(
            TestContext.Current.CancellationToken);
        status.ShouldNotBeNull();
        status.HasApprovedBackground.ShouldBeTrue();
        status.HasPendingBackground.ShouldBeFalse();
        A.CallTo(() => App.S3.DeleteObjectAsync(
                      A<Amazon.S3.Model.DeleteObjectRequest>.That.Matches(request =>
                          request.Key == "streamer-backgrounds/31/approved/old.jpg"),
                      A<CancellationToken>._))
         .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task User_without_linked_streamer_cannot_upload_background()
    {
        var user = await App.CreateUserAsync("regular");
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent([1, 2, 3]), "file", "not-an-image.png");

        var response = await App.CreateClientFor(user)
                                .PostAsync("/api/users/streamers/background", content, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        A.CallTo(() => App.S3.PutObjectAsync(A<Amazon.S3.Model.PutObjectRequest>._, A<CancellationToken>._))
         .MustNotHaveHappened();
    }

    private static MultipartFormDataContent CreateMultipartImage(byte[] imageBytes)
    {
        var content = new MultipartFormDataContent();
        var image = new ByteArrayContent(imageBytes);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(image, "file", "background.jpg");
        return content;
    }
}
