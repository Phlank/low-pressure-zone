using Discord.WebSocket;

namespace LowPressureZone.Discord.Modules;

public interface ISlashCommandModule
{
    Task ProcessSlashCommandAsync(SocketSlashCommand command);
}