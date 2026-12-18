using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LowPressureZone.Discord;

public class DiscordService(
    IOptions<DiscordConfiguration> config,
    DiscordSocketClient client,
    CommandHandler commandHandler,
    ILogger<DiscordService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(config.Value.BotToken))
        {
            logger.LogWarning("Discord bot token is not configured; discord service will not start.");
            return;
        }
        
        client.Log += DiscordLogger.Create(logger);
        client.Ready += commandHandler.RegisterSlashCommandsAsync;
        client.SlashCommandExecuted += commandHandler.HandleSlashCommandAsync;
        await client.LoginAsync(TokenType.Bot, config.Value.BotToken);
        await client.StartAsync();

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}