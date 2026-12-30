using System.Net;
using FluentEmail.Core;
using LowPressureZone.Api.IntegrationTests.Infrastructure;
using LowPressureZone.Identity;
using LowPressureZone.Identity.Domain;
using LowPressureZone.Identity.Domain.InvitationAggregate;
using Microsoft.EntityFrameworkCore;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.IntegrationTests.Users.Invites;

public sealed class ResendInviteTests(ApiFixture app) : ApiTestBase(app)
{
    [Fact]
    public async Task Admin_can_resend_invite_by_id()
    {
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var invitedUser = await UserTestData.CreateInvitedUserAsync(App, "pending@example.com");
        DateTime lastSentAt;
        Guid invitationId;
        await using (var scope = App.Services.CreateAsyncScope())
        {
            var identity = scope.ServiceProvider.GetRequiredService<IdentityContext>();
            var invitation = await identity.Invitations.SingleAsync(
                item => item.UserId == invitedUser.Id, TestContext.Current.CancellationToken);
            invitationId = invitation.Id;
            lastSentAt = invitation.LastSentDate;
        }

        var response = await App.CreateClientFor(admin).PostAsync(
            $"/api/users/invites/resend/{invitationId}", null, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await using var updatedScope = App.Services.CreateAsyncScope();
        var updated = await updatedScope.ServiceProvider.GetRequiredService<IdentityContext>()
                                     .Invitations.AsNoTracking()
                                     .SingleAsync(item => item.Id == invitationId,
                                                  TestContext.Current.CancellationToken);
        updated.LastSentDate.ShouldBeGreaterThanOrEqualTo(lastSentAt);
    }

    [Fact]
    public async Task Missing_invite_is_not_found()
    {
        var admin = await App.CreateUserAsync("admin", isAdmin: true);

        var response = await App.CreateClientFor(admin).PostAsync(
            $"/api/users/invites/resend/{Guid.NewGuid()}", null, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Closed_invite_cannot_be_resent(bool cancelled)
    {
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var user = await UserTestData.CreateInvitedUserAsync(App, "closed@example.com");
        var id = await UserTestData.CloseInvitationAsync(App, user.Id, cancelled);
        await using var scope = App.Services.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IdentityContext>();
        var invitation = await identity.Invitations.AsNoTracking().SingleAsync(
            i => i.Id == id, TestContext.Current.CancellationToken);
        var lastSent = invitation.LastSentDate;
        var emailFactory = App.Services.GetRequiredService<IFluentEmailFactory>();
        var sentCount = FakeItEasy.Fake.GetCalls(emailFactory).Count();

        var response = await App.CreateClientFor(admin).PostAsync(
            $"/api/users/invites/resend/{id}", null, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var anonymousResponse = await App.CreateAnonymousClient().GetAsync(
            $"/api/users/invites/resend?email={Uri.EscapeDataString(user.Email!)}",
            TestContext.Current.CancellationToken);
        anonymousResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        FakeItEasy.Fake.GetCalls(emailFactory).Count().ShouldBe(sentCount);
        var updated = await identity.Invitations.AsNoTracking().SingleAsync(
            i => i.Id == id, TestContext.Current.CancellationToken);
        updated.LastSentDate.ShouldBe(lastSent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Closed_invitation_rejects_both_transitions_without_mutation(bool cancelled)
    {
        var user = await UserTestData.CreateInvitedUserAsync(App, "closed@example.com");
        var id = await UserTestData.CloseInvitationAsync(App, user.Id, cancelled);
        await using var scope = App.Services.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IdentityContext>();
        var invitation = await identity.Invitations.SingleAsync(i => i.Id == id, TestContext.Current.CancellationToken);
        var lastSent = invitation.LastSentDate;
        var registeredAt = invitation.RegistrationDate;

        invitation.RecordResent(DateTime.UtcNow.AddDays(1)).IsError.ShouldBeTrue();
        invitation.MarkRegistered(DateTime.UtcNow.AddDays(1)).IsError.ShouldBeTrue();
        invitation.LastSentDate.ShouldBe(lastSent);
        invitation.RegistrationDate.ShouldBe(registeredAt);
        invitation.IsRegistered.ShouldBe(!cancelled);
    }

    [Fact]
    public void Invitation_factory_and_transitions_keep_dates_consistent()
    {
        var userId = Guid.NewGuid();
        var created = DateTime.UtcNow;
        var invitation = Invitation<Guid, AppUser>.Create(userId, created);
        invitation.UserId.ShouldBe(userId);
        invitation.InvitationDate.ShouldBe(created);
        invitation.LastSentDate.ShouldBe(created);
        invitation.RecordResent(created.AddMinutes(1)).IsSuccess.ShouldBeTrue();
        invitation.LastSentDate.ShouldBe(created.AddMinutes(1));
        invitation.MarkRegistered(created.AddMinutes(2)).IsSuccess.ShouldBeTrue();
        invitation.IsRegistered.ShouldBeTrue();
        invitation.RegistrationDate.ShouldBe(created.AddMinutes(2));
    }

    [Fact]
    public async Task Anonymous_user_can_request_a_resend_without_disclosing_account_state()
    {
        var user = await UserTestData.CreateInvitedUserAsync(App, "pending@example.com");

        var response = await App.CreateAnonymousClient().GetAsync(
            $"/api/users/invites/resend?email={Uri.EscapeDataString(user.Email!)}",
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Unknown_email_gets_the_same_empty_response()
    {
        var response = await App.CreateAnonymousClient().GetAsync(
            "/api/users/invites/resend?email=unknown%40example.com", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
