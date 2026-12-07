using System.Reflection;
using Discord.Commands;
using Discord.WebSocket;

namespace LowPressureZone.Discord;

public class TextCommandHandler(DiscordSocketClient client, CommandService commands, IServiceProvider services)
{
    public async Task InstallCommandsAsync()
    {
        client.MessageReceived += HandleCommandAsync;
        await commands.AddModulesAsync(assembly: Assembly.Load("LowPressureZone.Discord"),
                                       services: services);
    }

    private async Task HandleCommandAsync(SocketMessage socketMessage)
    {
        var message = socketMessage as SocketUserMessage;
        if (message is null) return;
        if (message.Author.IsBot) return;

        int argPos = 0;
        if (!message.HasCharPrefix('!', ref argPos)
            && !message.HasMentionPrefix(client.CurrentUser, ref argPos))
            return;

        var context = new SocketCommandContext(client, message);
        await commands.ExecuteAsync(context, argPos, services);
    }
}