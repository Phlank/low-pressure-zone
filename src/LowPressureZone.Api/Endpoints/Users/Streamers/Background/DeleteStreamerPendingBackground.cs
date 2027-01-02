using FastEndpoints;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Content.Application.Commands.Approvals;
using LowPressureZone.Content.Application.Commands.Approvals.CancelBackground;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Users.Streamers.Background;

public sealed class DeleteStreamerPendingBackground(UserManager<AppUser> userManager) : EndpointWithoutRequest
{
    public override void Configure() => Delete("/users/streamers/background/pending");

    public override async Task HandleAsync(CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user?.StreamerId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var cancellation = await new CancelBackgroundCommand(user.StreamerId.Value, user.Id, user.DisplayName, false)
            .ExecuteAsync(ct);
        this.ThrowIfDomainErrors(cancellation);
        if (cancellation.Value == ApprovalCommandOutcome.Conflict)
        {
            ThrowError("The background changed while cancelling. Please refresh and try again.", 409);
            return;
        }
        await Send.NoContentAsync(ct);
    }
}
