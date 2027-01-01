using Discord;
using Discord.WebSocket;
using LowPressureZone.Discord.RuneScape;

namespace LowPressureZone.Discord.Modules;

internal sealed class RuneScapeModule(RuneScapeCommandProcessor processor) : ISlashCommandModule
{
    public Task ProcessSlashCommandAsync(SocketSlashCommand command)
    {
        var text = command.Data.Options.FirstOrDefault(o => o.Name == "message")?.Value as string;
        return processor.ProcessAsync(text, new Interaction(command));
    }

    private sealed class Interaction(SocketSlashCommand command) : IRuneScapeInteraction
    {
        public Task RespondErrorAsync(string message) => command.RespondAsync(message, ephemeral: true, allowedMentions: AllowedMentions.None);
        public Task DeferAsync() => command.DeferAsync();
        public async Task SendGifAsync(System.IO.Stream gif) =>
            await command.FollowupWithFileAsync(gif, "runescape-text.gif", allowedMentions: AllowedMentions.None);
        public async Task FollowupErrorAsync(string message) =>
            await command.FollowupAsync(message, ephemeral: true, allowedMentions: AllowedMentions.None);
    }
}
