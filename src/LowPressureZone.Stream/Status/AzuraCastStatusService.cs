using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.ApiSchema;
using LowPressureZone.Adapter.AzuraCast.Clients;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LowPressureZone.Stream.Status;

[RegisterService<IStreamStatusService>(LifeTime.Singleton)]
public sealed class AzuraCastStatusService(
    IAzuraCastClient client,
    IStreamBackgroundCache backgroundCache,
    ILogger<AzuraCastStatusService> logger)
    : BackgroundService, IStreamStatusService
{
    private readonly Lock _statusLock = new();

    public StreamStatus? Status { get; private set; }
    public CachedStreamBackground? CachedBackground => backgroundCache.CachedBackground;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(cancellationToken: stoppingToken))
        {
            await RefreshStatusAsync(stoppingToken);
        }
    }

    [SuppressMessage("Performance",
                     "CA1848:Use the LoggerMessage delegates",
                     Justification = "Not performance sensitive")]
    private async Task RefreshStatusAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            var result = await client.GetNowPlayingAsync();
            if (!result.IsSuccess)
            {
                logger.LogError($"{nameof(AzuraCastStatusService)}: Unable to retrieve status from AzuraCast");
                return;
            }

            var content = result.Value;
            await backgroundCache.RefreshAsync(content, ct);
            lock (_statusLock)
            {
                DateTimeOffset? startTime = null;
                if (content.Live.BroadcastStart.HasValue)
                    startTime = DateTimeOffset.FromUnixTimeSeconds(content.Live.BroadcastStart.Value);
                else if (content.CurrentSong is not null)
                    startTime = DateTimeOffset.FromUnixTimeSeconds(content.CurrentSong.PlayedAt);

                TimeSpan? duration = null;
                if (content.CurrentSong is not null && !content.Live.BroadcastStart.HasValue)
                    duration = TimeSpan.FromSeconds(content.CurrentSong.Duration);

                Status = new StreamStatus
                {
                    IsOnline = content.IsOnline,
                    IsLive = content.Live.IsLive,
                    IsStatusStale = false,
                    HasCustomBackground = backgroundCache.CachedBackground is not null,
                    BackgroundVersion = backgroundCache.CachedBackground?.Version,
                    Name = GetStreamName(content),
                    Type = "AzuraCast",
                    ListenerCount = content.Listeners.Current,
                    StartedAt = startTime,
                    Duration = duration,
                    Mounts = content.Station
                                    .Mounts
                                    .OrderBy(mount => mount.Name, StringComparer.InvariantCultureIgnoreCase)
                                    .Select(mount => new Mount(mount.Name, mount.Url))
                };
            }
        }
        catch (HttpRequestException httpRequestException)
        {
            logger.LogError(httpRequestException,
                            "Unable to retrieve status from server: The request failed due to an underlying issue such as network connectivity, DNS failure, server certificate validation or timeout.");
        }
        catch (TaskCanceledException taskCanceledException)
        {
            logger.LogError(taskCanceledException,
                            "Unable to retrieve status from server: The request failed due to timeout.");
        }
        catch (JsonException jsonException)
        {
            logger.LogError(jsonException,
                            "Unable to retrieve status from server: The JSON is invalid. -or- TValue is not compatible with the JSON. -or- There is remaining data in the stream.");
        }
        catch (Exception otherException)
        {
            logger.LogError(otherException, "Unable to retrieve status from server: Unspecified exception was thrown.");
        }
    }

    /// <summary>
    ///     Stream name is either the streamer name (if live) or "Artist - Title".
    /// </summary>
    /// <param name="nowPlaying"></param>
    /// <returns></returns>
    private static string GetStreamName(NowPlaying nowPlaying)
    {
        var streamerName = nowPlaying.Live.StreamerName;
        if (string.IsNullOrEmpty(streamerName))
            streamerName = nowPlaying.CurrentSong?.Streamer;

        if (!string.IsNullOrEmpty(streamerName))
            return streamerName;

        var songArtist = nowPlaying.CurrentSong?.Song.Artist ?? "Unknown";
        var songTitle = nowPlaying.CurrentSong?.Song.Title;
        if (songTitle is null or "" or "Live")
            return $"{songArtist}".Trim('-', ' ');

        return $"{songArtist} - {songTitle}".Trim('-', ' ');
    }
}