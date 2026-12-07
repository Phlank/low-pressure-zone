using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LowPressureZone.Discord;

public class DiscordService(IOptions<DiscordConfiguration> config, DiscordSocketClient client, ILogger<DiscordService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(config.Value.BotToken)) return;
        client.Log += DiscordLogger.Create(logger);
        await client.LoginAsync(TokenType.Bot, config.Value.BotToken);
        await client.StartAsync();
        
        throw new NotImplementedException();
    }
}