using System.Net;
using FluentEmail.Core;
using LowPressureZone.Api.IntegrationTests.Infrastructure;
using LowPressureZone.Data;
using LowPressureZone.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using static LowPressureZone.Api.IntegrationTests.Infrastructure.TestData;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.IntegrationTests.Users.Invites;

public sealed class PostInviteTests(ApiFixture app) : ApiTestBase(app)
{
    [Fact]
    public async Task Invited_user_can_register_using_emailed_link()
    {
        const string emailAddress = "invitee@example.com";
        const string username = "new-user";
        const string displayName = "New User";
        var ct = TestContext.Current.CancellationToken;
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var community = await App.AddCommunityAsync("Community");
        var email = App.Services.GetRequiredService<IFluentEmailFactory>().Create();
        var previousCalls = FakeItEasy.Fake.GetCalls(email).Count();
        A.CallTo(() => AzuraCast.PostStreamerAsync(username, A<string>._, displayName)).Returns(Ok(87));

        var inviteResponse = await App.CreateClientFor(admin).PostAsJsonAsync(
            "/api/users/invites",
            new { email = emailAddress, communityId = community.Id, isPerformer = true, isOrganizer = false }, ct);
        inviteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var emailCalls = FakeItEasy.Fake.GetCalls(email).Skip(previousCalls).ToList();
        emailCalls.ShouldContain(call => call.Method.Name == nameof(IFluentEmail.To)
                                         && (string?)call.Arguments[0] == emailAddress);
        emailCalls.ShouldContain(call => call.Method.Name == nameof(IFluentEmail.SendAsync));
        var body = (string)emailCalls.Single(call => call.Method.Name == nameof(IFluentEmail.Body)).Arguments[0]!;
        var link = new Uri(body.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                               .Select(line => line.Trim())
                               .Single(line => Uri.TryCreate(line, UriKind.Absolute, out _)));
        var context = QueryHelpers.ParseQuery(link.Query)["context"].ToString();
        context.ShouldNotBeNullOrEmpty();

        Guid userId;
        await using (var scope = App.Services.CreateAsyncScope())
        {
            var identity = scope.ServiceProvider.GetRequiredService<IdentityContext>();
            var invitedUser = await identity.Users.SingleAsync(user => user.Email == emailAddress, ct);
            userId = invitedUser.Id;
            var invitation = await identity.Invitations.SingleAsync(item => item.UserId == userId, ct);
            invitation.IsRegistered.ShouldBeFalse();
        }

        var client = App.CreateAnonymousClient();
        var verifyUrl = $"/api/users/verifytoken?context={Uri.EscapeDataString(context)}&provider=Default&purpose=Invite";
        var verifyResponse = await client.GetAsync(verifyUrl, ct);
        verifyResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var registerResponse = await client.PostAsJsonAsync(
            "/api/users/register",
            new
            {
                context,
                displayName,
                username,
                password = UserTestData.ValidPassword,
                confirmPassword = UserTestData.ValidPassword
            }, ct);
        registerResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using (var scope = App.Services.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var registeredUser = await userManager.FindByIdAsync(userId.ToString());
            registeredUser.ShouldNotBeNull();
            registeredUser.UserName.ShouldBe(username);
            registeredUser.DisplayName.ShouldBe(displayName);
            registeredUser.EmailConfirmed.ShouldBeTrue();
            registeredUser.TwoFactorEnabled.ShouldBeTrue();
            registeredUser.LockoutEnabled.ShouldBeFalse();
            registeredUser.StreamerId.ShouldBe(87);
            (await userManager.CheckPasswordAsync(registeredUser, UserTestData.ValidPassword)).ShouldBeTrue();

            var identity = scope.ServiceProvider.GetRequiredService<IdentityContext>();
            var invitation = await identity.Invitations.SingleAsync(item => item.UserId == userId, ct);
            invitation.IsRegistered.ShouldBeTrue();
            invitation.RegistrationDate.ShouldNotBeNull();
            var relationship = await scope.ServiceProvider.GetRequiredService<DataContext>()
                                          .Relationships.SingleAsync(item => item.UserId == userId, ct);
            relationship.CommunityId.ShouldBe(community.Id);
            relationship.IsPerformer.ShouldBeTrue();
            relationship.IsOrganizer.ShouldBeFalse();
        }

        var usedTokenResponse = await client.GetAsync(verifyUrl, ct);
        usedTokenResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_invites_user_to_community()
    {
        var admin = await App.CreateUserAsync("admin", isAdmin: true);
        var community = await App.AddCommunityAsync("Community");

        var response = await App.CreateClientFor(admin).PostAsJsonAsync(
            "/api/users/invites",
            new { email = "new-member@example.com", communityId = community.Id, isPerformer = true, isOrganizer = false },
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await using var scope = App.Services.CreateAsyncScope();
        var identity = scope.ServiceProvider.GetRequiredService<IdentityContext>();
        var invitedUser = await identity.Users.SingleAsync(
            user => user.Email == "new-member@example.com", TestContext.Current.CancellationToken);
        invitedUser.LockoutEnabled.ShouldBeTrue();
        invitedUser.LockoutEnd.ShouldNotBeNull();
        invitedUser.LockoutEnd.Value.Year.ShouldBe(9999);
        var invitation = await identity.Invitations.SingleAsync(
            item => item.UserId == invitedUser.Id, TestContext.Current.CancellationToken);
        invitation.IsRegistered.ShouldBeFalse();
        var relationship = await scope.ServiceProvider.GetRequiredService<DataContext>()
                                 .Relationships.SingleAsync(item => item.UserId == invitedUser.Id,
                                                            TestContext.Current.CancellationToken);
        relationship.CommunityId.ShouldBe(community.Id);
        relationship.IsPerformer.ShouldBeTrue();
        relationship.IsOrganizer.ShouldBeFalse();
    }

    [Fact]
    public async Task Missing_community_is_not_found()
    {
        var admin = await App.CreateUserAsync("admin", isAdmin: true);

        var response = await App.CreateClientFor(admin).PostAsJsonAsync(
            "/api/users/invites",
            new { email = "new-member@example.com", communityId = Guid.NewGuid(), isPerformer = true, isOrganizer = false },
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_user_is_unauthorized()
    {
        var response = await App.CreateAnonymousClient().PostAsJsonAsync(
            "/api/users/invites",
            new { email = "new-member@example.com", communityId = Guid.NewGuid(), isPerformer = true, isOrganizer = false },
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
