using Discord;
using Discord.Commands;
using Discord.WebSocket;
using LowPressureZone.TrackLookup;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LowPressureZone.Discord.Extensions;

public static class DiscordWebApplicationBuilderExtensions
{
    public static void AddDiscord(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<DiscordConfiguration>(builder.Configuration.GetSection(DiscordConfiguration.Name));
        builder.Services.AddSingleton(new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.MessageContent | GatewayIntents.AllUnprivileged
        });
        builder.Services.AddSingleton<DiscordSocketClient>();
        builder.Services.AddSingleton(new CommandServiceConfig { DefaultRunMode = RunMode.Async });
        builder.Services.AddSingleton<CommandService>();
        builder.Services.AddSingleton<TextCommandHandler>();
        builder.Services.AddTrackLookup();
        builder.Services.AddHostedService<DiscordService>();
    }
}