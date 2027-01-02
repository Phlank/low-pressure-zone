using Discord;
using Discord.Commands;
using Discord.WebSocket;
using LowPressureZone.Discord.Modules;
using LowPressureZone.Discord.RuneScape;
using LowPressureZone.Runescape;
using LowPressureZone.SongId.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
        builder.Services.AddSingleton<CommandHandler>();

        builder.Services.AddKeyedScoped<ISlashCommandModule, LinkModule>(CommandHandler.LinkCommandName);
        builder.Services.AddSingleton<IRuneScapeGifRenderer, RuneScapeGifRenderer>();
        builder.Services.AddSingleton<RuneScapeCommandProcessor>();
        builder.Services.AddKeyedScoped<ISlashCommandModule, RuneScapeModule>(CommandHandler.RuneScapeCommandName);

        if (builder.Configuration.GetSection(AudDConfiguration.Name).Exists()
            || builder.Configuration.GetSection(AcrCloudConfiguration.Name).Exists())
        {
            builder.Services.AddKeyedScoped<ISlashCommandModule, SongIdModule>(CommandHandler.IdCommandName);
        }
        builder.Services.AddHostedService<DiscordService>();
    }
}