using Discord;
using Microsoft.Extensions.Logging;

namespace LowPressureZone.Discord;

public class DiscordLogger
{
    private static readonly Dictionary<LogSeverity, LogLevel> LogLevels = new()
    {
        { LogSeverity.Critical, LogLevel.Critical },
        { LogSeverity.Error, LogLevel.Error },
        { LogSeverity.Warning, LogLevel.Warning },
        { LogSeverity.Info, LogLevel.Information },
        { LogSeverity.Verbose, LogLevel.Debug },
        { LogSeverity.Debug, LogLevel.Trace }
    };

    public static Func<LogMessage, Task> Create(ILogger logger) => message =>
    {
#pragma warning disable CA2254
        logger.Log(LogLevels[message.Severity], message.Exception, message.Message);
#pragma warning restore CA2254
        return Task.CompletedTask;
    };
}