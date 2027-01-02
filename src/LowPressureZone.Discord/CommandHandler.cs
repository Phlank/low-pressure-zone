using Discord;
using Discord.WebSocket;
using LowPressureZone.Discord.Modules;
using LowPressureZone.Discord.RuneScape;
using LowPressureZone.Runescape;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LowPressureZone.Discord;

public class CommandHandler(
    DiscordSocketClient client,
    IServiceScopeFactory scopeFactory,
    ILogger<CommandHandler> logger)
{
    public const string LinkCommandName = "link";
    public const string IdCommandName = "id";
    public const string RuneScapeCommandName = "rs";

    private static SlashCommandProperties LinkCommand => new SlashCommandBuilder().WithName(LinkCommandName)
                                                                                  .WithDescription("Finds a song by artist and title on Soundcloud.")
                                                                                  .AddOption("artist", ApplicationCommandOptionType.String, "Artist of the track", isRequired: true)
                                                                                  .AddOption("title", ApplicationCommandOptionType.String, "Title of the track", isRequired: true)
                                                                                  .Build();

    private static SlashCommandProperties IdCommand => new SlashCommandBuilder().WithName(IdCommandName)
                                                                                .WithDescription("Attempt to identify the song currently playing on the stream.")
                                                                                .Build();

    internal static SlashCommandProperties RuneScapeCommand => new SlashCommandBuilder()
        .WithName(RuneScapeCommandName)
        .WithDescription("Create a RuneScape-style text GIF.")
        .AddOption(new SlashCommandOptionBuilder()
            .WithName("message")
            .WithDescription("Message and optional effect prefixes, e.g. glow1:wave2:hello")
            .WithType(ApplicationCommandOptionType.String)
            .WithRequired(true)
            .WithMaxLength(RuneScapeMessage.MaxLength))
        .Build();

    private List<SlashCommandProperties> SlashCommands
    {
        get
        {
            using var scope = scopeFactory.CreateScope();
            var commands = new List<SlashCommandProperties>();
            if (scope.ServiceProvider.GetKeyedService<ISlashCommandModule>(LinkCommandName) != null)
                commands.Add(LinkCommand);
            if (scope.ServiceProvider.GetKeyedService<ISlashCommandModule>(IdCommandName) != null)
                commands.Add(IdCommand);
            if (scope.ServiceProvider.GetKeyedService<ISlashCommandModule>(RuneScapeCommandName) != null)
                commands.Add(RuneScapeCommand);
            return commands;
        }
    }

    public async Task RegisterSlashCommandsAsync()
    {
        foreach (var command in SlashCommands)
        {
            logger.LogInformation($"Registering Discord command /{command.Name}");
            await client.CreateGlobalApplicationCommandAsync(command);
        }
    }

    public async Task HandleSlashCommandAsync(SocketSlashCommand command)
    {
        logger.LogInformation("Received slash command {CommandName} from user {UserId}",
                              command.CommandName,
                              command.User.Id);
        await using var scope = scopeFactory.CreateAsyncScope();
        var module = scope.ServiceProvider.GetRequiredKeyedService<ISlashCommandModule>(command.CommandName);
        await module.ProcessSlashCommandAsync(command);
    }
}