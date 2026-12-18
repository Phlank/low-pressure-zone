using Discord;
using Discord.WebSocket;
using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Exceptions;
using LowPressureZone.Core;
using LowPressureZone.SongId;
using LowPressureZone.SongId.Clients;
using LowPressureZone.Stream.Status;
using LowPressureZone.Stream.Store;
using Microsoft.Extensions.Logging;

namespace LowPressureZone.Discord.Modules;

[RegisterService<SongIdModule>(LifeTime.Scoped)]
public class SongIdModule(
    IStreamStatusService status,
    IStreamAudioStore streamAudio,
    IEnumerable<ISongIdClient> songIdClients,
    ILogger<SongIdModule> logger)
    : ISlashCommandModule
{
    private static readonly SemaphoreSlim ProcessingLock = new(1, 1);
    
    public async Task ProcessSlashCommandAsync(SocketSlashCommand command)
    {
        if (!songIdClients.Any())
        {
            logger.LogInformation("No SongIdClients available.");
            await command.RespondAsync("This command is currently unavailable.");
            return;
        }

        if (!await ProcessingLock.WaitAsync(0))
        {
            await command.RespondAsync("Song identification is already in progress.", ephemeral: true);
            return;
        }

        await command.DeferAsync();

        _ = Task.Run(async () =>
        {
            try
            {
                logger.LogWarning("Processing song identification.");
                var result = await IdentifyAsync(GetMount());

                if (result.IsError)
                {
                    logger.LogError("Error: {Error}", result.Error);
                    await command.FollowupAsync("Error: " + result.Error);
                    return;
                }

                var song = result.Value;
                var embed = new EmbedBuilder().WithTitle($"{song.Artist} - {song.Title}")
                                              .WithColor(Constants.LpzGreen)
                                              .WithDescription($"**Album:** {song.Album}\n" +
                                                               $"**Release Date:** {song.ReleaseDate}\n" +
                                                               $"**Label:** {song.Label}");
                if (!string.IsNullOrEmpty(song.Link))
                {
                    embed = embed.WithUrl(song.Link);
                }

                await command.FollowupAsync(embed: embed.Build());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing song identification.");
                await command.FollowupAsync("I am idiot", ephemeral: true);
            }
            finally
            {
                ProcessingLock.Release();
            }
        });
    }

    private async Task<Result<SongIdResult, string>> IdentifyAsync(Uri mount)
    {
        logger.LogWarning("Retrieving audio from stream at {MountUrl}", mount);
        using var audio = await streamAudio.GetStreamingAudioBytesAsync(TimeSpan.FromSeconds(12), mount);
        if (audio.Length == 0)
            return Results.Err<SongIdResult>("No audio data was captured from the stream.");

        Result<SongIdResult, string> result = Results.Err<SongIdResult>("No SongIdClients executed.");
        foreach (var client in songIdClients)
        {
            logger.LogWarning("Identifying song using {ClientName}", client.GetType().Name);
            result = await client.IdentifySongAsync(audio.ToArray());
            if (!result.IsError)
                return result;
            logger.LogWarning("Failed to identify song using {ClientName}: {Error}",
                              client.GetType().Name,
                              result.Error);
        }

        return result;
    }

    private Uri GetMount()
    {
        var mount = status.Status?.Mounts.FirstOrDefault();

        if (mount is null)
        {
            throw new AzuraCastStateException("No mount point is currently available in the stream status."); 
        }

        return new Uri(mount.Url);
    }
}