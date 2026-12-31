using System.Net;
using Amazon.S3.Model;
using LowPressureZone.Api.Endpoints.Approvals;
using LowPressureZone.Api.IntegrationTests.Infrastructure;
using LowPressureZone.Data;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using LowPressureZone.Content.Domain.StreamerBackgroundAggregate;
using Microsoft.EntityFrameworkCore;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.IntegrationTests.Approvals;

public sealed class ApprovalTests(ApiFixture app) : ApiTestBase(app)
{
    [Theory]
    [InlineData("approve", "Approved")]
    [InlineData("reject", "Rejected")]
    public async Task Moderation_retains_history_and_stale_decisions_cannot_change_a_new_submission(string action,
                                                                                                    string status)
    {
        var streamer = await App.CreateUserAsync("streamer", 71);
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var approval = await AddPendingAsync(streamer);
        var client = App.CreateClientFor(admin);

        var response = await client.PostAsync($"/api/approvals/{approval.Id}/{action}", null,
                                               TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await GetListAsync(client, "pending")).ShouldBeEmpty();
        var history = (await GetListAsync(client, "history")).Single();
        history.Id.ShouldBe(approval.Id);
        history.Status.ShouldBe(status);
        history.SubjectName.ShouldBe("streamer");
        history.ResolvedByName.ShouldBe("admin");
        history.ResolvedAt.ShouldNotBeNull();
        history.CanPreview.ShouldBeFalse();

        var next = await AddPendingAsync(streamer);
        var repeated = await client.PostAsync($"/api/approvals/{approval.Id}/approve", null,
                                               TestContext.Current.CancellationToken);
        repeated.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetListAsync(client, "pending")).Single().Id.ShouldBe(next.Id);
        (await GetListAsync(client, "history")).Count.ShouldBe(1);
        await using var scope = App.Services.CreateAsyncScope();
        var background = await scope.ServiceProvider.GetRequiredService<DataContext>().StreamerBackgrounds.SingleAsync(
            TestContext.Current.CancellationToken);
        background.PendingS3Key.ShouldBe($"pending/{next.Id}.png");
        if (action == "approve") background.ApprovedS3Key.ShouldBe($"pending/{approval.Id}.png");
        else
        {
            background.ApprovedS3Key.ShouldBeNull();
            A.CallTo(() => App.S3.DeleteObjectAsync(
                A<DeleteObjectRequest>.That.Matches(request => request.Key == $"pending/{approval.Id}.png"),
                A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        }
    }

    [Theory]
    [InlineData("/api/users/streamers/background/pending", false)]
    [InlineData("/api/users/streamers/background", true)]
    public async Task Owner_removal_records_cancellation_and_preserves_resolved_history(string path, bool removeApproved)
    {
        var streamer = await App.CreateUserAsync("streamer", 72);
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var previous = await AddPendingAsync(streamer);
        var adminClient = App.CreateClientFor(admin);
        (await adminClient.PostAsync($"/api/approvals/{previous.Id}/approve", null,
                                       TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var pending = await AddPendingAsync(streamer);

        var response = await App.CreateClientFor(streamer).DeleteAsync(path, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var history = await GetListAsync(adminClient, "history");
        history.Count.ShouldBe(2);
        history.Single(item => item.Id == previous.Id).Status.ShouldBe("Approved");
        history.Single(item => item.Id == pending.Id).Status.ShouldBe("Cancelled");
        history.Single(item => item.Id == pending.Id).ResolvedByName.ShouldBe("streamer");
        (await GetListAsync(adminClient, "pending")).ShouldBeEmpty();
        await using var scope = App.Services.CreateAsyncScope();
        var background = await scope.ServiceProvider.GetRequiredService<DataContext>().StreamerBackgrounds.SingleAsync(
            TestContext.Current.CancellationToken);
        background.PendingS3Key.ShouldBeNull();
        if (removeApproved) background.ApprovedS3Key.ShouldBeNull();
        else background.ApprovedS3Key.ShouldBe($"pending/{previous.Id}.png");
        A.CallTo(() => App.S3.DeleteObjectAsync(
            A<DeleteObjectRequest>.That.Matches(request => request.Key == $"pending/{pending.Id}.png"),
            A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Preview_is_credential_protected_pending_only_and_not_cached()
    {
        var streamer = await App.CreateUserAsync("streamer", 73);
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var approval = await AddPendingAsync(streamer);
        byte[] bytes = [1, 2, 3, 4];
        A.CallTo(() => App.S3.GetObjectAsync(
            A<GetObjectRequest>.That.Matches(request => request.Key == $"pending/{approval.Id}.png"),
            A<CancellationToken>._)).ReturnsLazily(() => new GetObjectResponse
            {
                ResponseStream = new MemoryStream(bytes)
            });
        var client = App.CreateClientFor(admin);

        var response = await client.GetAsync($"/api/approvals/{approval.Id}/preview", TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("image/png");
        response.Headers.CacheControl?.NoStore.ShouldBeTrue();
        (await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)).ShouldBe(bytes);
        (await client.PostAsync($"/api/approvals/{approval.Id}/reject", null,
                                  TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetAsync($"/api/approvals/{approval.Id}/preview",
                                TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        A.CallTo(() => App.S3.GetObjectAsync(A<GetObjectRequest>._, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("ordinary", HttpStatusCode.Forbidden)]
    [InlineData("organizer", HttpStatusCode.OK)]
    [InlineData("admin", HttpStatusCode.OK)]
    public async Task Every_approval_endpoint_requires_an_admin_or_organizer(string role, HttpStatusCode expected)
    {
        var streamer = await App.CreateUserAsync("streamer", 74);
        var approval = await AddPendingAsync(streamer);
        var user = await App.CreateUserAsync("reviewer", isAdmin: role == "admin");
        if (role == "organizer") await App.MakeOrganizerAsync(user);
        var client = role == "anonymous" ? App.CreateAnonymousClient() : App.CreateClientFor(user);
        A.CallTo(() => App.S3.GetObjectAsync(A<GetObjectRequest>._, A<CancellationToken>._))
         .ReturnsLazily(() => new GetObjectResponse { ResponseStream = new MemoryStream([1]) });

        (await client.GetAsync("/api/approvals", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(expected);
        (await client.GetAsync("/api/approvals?view=history",
                                TestContext.Current.CancellationToken)).StatusCode.ShouldBe(expected);
        (await client.GetAsync($"/api/approvals/{approval.Id}/preview",
                                TestContext.Current.CancellationToken)).StatusCode.ShouldBe(expected);
        var decisionExpected = expected == HttpStatusCode.OK ? HttpStatusCode.NoContent : expected;
        (await client.PostAsync($"/api/approvals/{approval.Id}/approve", null,
                                  TestContext.Current.CancellationToken)).StatusCode.ShouldBe(decisionExpected);
        var rejected = expected == HttpStatusCode.OK ? await AddPendingAsync(streamer) : approval;
        (await client.PostAsync($"/api/approvals/{rejected.Id}/reject", null,
                                  TestContext.Current.CancellationToken)).StatusCode.ShouldBe(decisionExpected);
    }

    [Fact]
    public async Task Invalid_scope_missing_ids_and_removed_moderation_routes_are_handled()
    {
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var client = App.CreateClientFor(admin);
        (await client.GetAsync("/api/approvals?view=invalid",
                                TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        foreach (var id in new[] { Guid.NewGuid().ToString(), "not-a-guid" })
        {
            (await client.GetAsync($"/api/approvals/{id}/preview",
                                    TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            foreach (var action in new[] { "approve", "reject" })
                (await client.PostAsync($"/api/approvals/{id}/{action}", null,
                                          TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        (await client.GetAsync("/api/users/streamers/background/pending",
                                TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync("/api/users/streamers/background/pending/74",
                                TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.PostAsync("/api/users/streamers/background/pending/74/approve", null,
                                  TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.DeleteAsync("/api/users/streamers/background/pending/74",
                                   TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public void Invalid_domain_operations_return_rule_errors_without_mutating_approval()
    {
        Approval.Create(ApprovalType.StreamerBackground, Guid.Empty, Guid.NewGuid(), "streamer").IsError.ShouldBeTrue();
        Approval.Create((ApprovalType)99, Guid.NewGuid(), Guid.NewGuid(), "streamer").IsError.ShouldBeTrue();
        var actorId = Guid.NewGuid();
        var approval = Approval.Create(ApprovalType.StreamerBackground, Guid.NewGuid(), actorId, "streamer").Value;
        approval.Resolve(ApprovalStatus.Pending, actorId, "admin", null).IsError.ShouldBeTrue();
        approval.Resolve((ApprovalStatus)99, actorId, "admin", null).IsError.ShouldBeTrue();
        approval.Resolve(ApprovalStatus.Approved, Guid.Empty, "admin", null).IsError.ShouldBeTrue();
        approval.Status.ShouldBe(ApprovalStatus.Pending);
        approval.ResolvedAt.ShouldBeNull();
        approval.Resolve(ApprovalStatus.Approved, actorId, "admin", null).IsSuccess.ShouldBeTrue();
        approval.Resolve(ApprovalStatus.Rejected, actorId, "admin", null).IsError.ShouldBeTrue();
        approval.Status.ShouldBe(ApprovalStatus.Approved);
    }

    private async Task<Approval> AddPendingAsync(AppUser user)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DataContext>();
        var background = await context.StreamerBackgrounds.SingleOrDefaultAsync(
            candidate => candidate.StreamerId == user.StreamerId, TestContext.Current.CancellationToken);
        if (background is null)
        {
            background = StreamerBackground.Create(user.StreamerId!.Value).Value;
            context.StreamerBackgrounds.Add(background);
        }

        var approval = Approval.Create(ApprovalType.StreamerBackground, background.Id, user.Id, user.DisplayName).Value;
        background.SubmitPending($"pending/{approval.Id}.png", "image/png");
        context.Approvals.Add(approval);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return approval;
    }

    private static async Task<List<ApprovalResponse>> GetListAsync(HttpClient client, string view)
    {
        var response = await client.GetAsync($"/api/approvals?view={view}", TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var approvals = await response.Content.ReadFromJsonAsync<List<ApprovalResponse>>(TestContext.Current.CancellationToken);
        approvals.ShouldNotBeNull();
        return approvals;
    }
}
