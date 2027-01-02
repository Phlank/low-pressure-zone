using FastEndpoints;
using LowPressureZone.Api.Extensions;
using LowPressureZone.Content.Application.Commands.Approvals;
using LowPressureZone.Content.Application.Commands.Approvals.ResolveApproval;
using LowPressureZone.Content.Domain.ApprovalAggregate;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Endpoints.Approvals;

public abstract class ResolveApprovalEndpoint(UserManager<AppUser> userManager, ApprovalStatus status)
    : EndpointWithoutRequest
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var result = await new ResolveApprovalCommand(Route<Guid>("id"), status, user.Id, user.DisplayName).ExecuteAsync(ct);
        this.ThrowIfDomainErrors(result);
        if (result.Value == ApprovalCommandOutcome.NotFound)
            await Send.NotFoundAsync(ct);
        else if (result.Value == ApprovalCommandOutcome.Conflict)
            ThrowError("This approval has already changed. Please refresh and try again.", 409);
        else
            await Send.NoContentAsync(ct);
    }
}
