using FastEndpoints;
using LowPressureZone.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Identity.Application.Commands.Lock;

public class LockUserHandler(UserManager<AppUser> userManager) : ICommandHandler<LockUserCommand>
{
    public async Task ExecuteAsync(LockUserCommand command, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(command.UserId.ToString());
        if (user is null) return;
        await userManager.SetLockoutEnabledAsync(user, true);
    }
}