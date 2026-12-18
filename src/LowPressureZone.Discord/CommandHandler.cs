using Discord;
using Discord.WebSocket;
using LowPressureZone.Discord.Modules;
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

    private static SlashCommandProperties LinkCommand => new SlashCommandBuilder().WithName(LinkCommandName)
                                                                                  .WithDescription("Finds a song by artist and title on Soundcloud.")
                                                                                  .Build();

    private static SlashCommandProperties IdCommand => new SlashCommandBuilder().WithName(IdCommandName)
                                                                                .WithDescription("Attempt to identify the song currently playing on the stream.")
                                                                                .Build();

    private List<SlashCommandProperties> SlashCommands
    {
        get
        {
            using var scope = scopeFactory.CreateScope();
            List<SlashCommandProperties> commands = [];
            if (scope.ServiceProvider.GetKeyedService<ISlashCommandModule>(LinkCommandName) != null)
                commands.Add(LinkCommand);
            if (scope.ServiceProvider.GetKeyedService<ISlashCommandModule>(IdCommandName) != null)
                commands.Add(IdCommand);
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