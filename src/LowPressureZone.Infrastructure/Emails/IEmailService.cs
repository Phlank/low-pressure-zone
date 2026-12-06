using FluentEmail.Core.Models;
using LowPressureZone.Core;
using LowPressureZone.Infrastructure.Identity;

namespace LowPressureZone.Infrastructure.Emails;

public interface IEmailService
{
    Task SendTwoFactorEmailAsync(string toAddress, string username, string code);
    Task SendInviteEmailAsync(string toAddress, TokenContext context);
    Task SendResetPasswordEmailAsync(string toAddress, string username, TokenContext context);
    Task<Result<bool, SendResponse>> SendAdminMessageAsync(string message, string subject);
    Task<Result<NoValue, SendResponse>> SendAdminException(Exception? ex,
                                                           string process,
                                                           string? additionalMessage = null);
    Task SendSlotReminderEmailAsync(string toAddress, DateTimeOffset reminderTime, DateTimeOffset slotStartTime);
}