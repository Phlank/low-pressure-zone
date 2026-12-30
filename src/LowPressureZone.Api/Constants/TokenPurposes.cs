using LowPressureZone.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using AppUser = LowPressureZone.Identity.Domain.AppUserAggregate.AppUser;

namespace LowPressureZone.Api.Constants;

internal static class TokenPurposes
{
    public const string Invite = "Invite";
    public const string ResetPassword = UserManager<AppUser>.ResetPasswordTokenPurpose;
}