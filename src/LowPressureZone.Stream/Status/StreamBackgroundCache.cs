using LowPressureZone.Adapter.AzuraCast.ApiSchema;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Data;
using LowPressureZone.Infrastructure.Adapters;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;
using Amazon.Runtime;

namespace LowPressureZone.Stream.Status;

[RegisterService<IStreamBackgroundCache>(LifeTime.Singleton)]
public sealed class StreamBackgroundCache(
    IAzuraCastClient azuraCast,
    IServiceScopeFactory scopeFactory,
    IS3Adapter s3,
    ILogger<StreamBackgroundCache> logger) : IStreamBackgroundCache
{
    private readonly Lock _lock = new();
    private int? _streamerId;
    private string? _activeStreamerName;
    private string? _approvedS3Key;
    private CachedStreamBackground? _cachedBackground;

    public CachedStreamBackground? CachedBackground
    {
        get
        {
            lock (_lock) return _cachedBackground;
        }
    }

    public async Task RefreshAsync(NowPlaying nowPlaying, CancellationToken ct)
    {
        if (!nowPlaying.Live.IsLive)
        {
            Clear();
            return;
        }

        var liveName = nowPlaying.Live.StreamerName;
        if (string.IsNullOrWhiteSpace(liveName))
            liveName = nowPlaying.CurrentSong?.Streamer ?? string.Empty;
        if (string.IsNullOrWhiteSpace(liveName))
        {
            Clear();
            return;
        }

        int? streamerId;
        lock (_lock)
            streamerId = string.Equals(_activeStreamerName, liveName, StringComparison.OrdinalIgnoreCase)
                             ? _streamerId
                             : null;

        if (streamerId is null)
        {
            var streamersResult = await azuraCast.GetStreamersAsync();
            if (!streamersResult.IsSuccess)
            {
                Clear();
                return;
            }

            var streamer = streamersResult.Value.FirstOrDefault(candidate =>
                string.Equals(candidate.StreamerUsername, liveName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(candidate.DisplayName, liveName, StringComparison.OrdinalIgnoreCase));
            if (streamer is null)
            {
                Clear();
                return;
            }

            streamerId = streamer.Id;
            lock (_lock)
            {
                _streamerId = streamerId;
                _activeStreamerName = liveName;
                _approvedS3Key = null;
                _cachedBackground = null;
            }
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
        var background = await dataContext.StreamerBackgrounds
                                          .AsNoTracking()
                                          .Where(candidate => candidate.StreamerId == streamerId.Value)
                                          .FirstOrDefaultAsync(ct);
        var approvedKey = background?.ApprovedS3Key;
        var approvedContentType = background?.ApprovedContentType;
        if (string.IsNullOrWhiteSpace(approvedKey) || string.IsNullOrWhiteSpace(approvedContentType))
        {
            Clear(streamerId);
            return;
        }

        lock (_lock)
        {
            if (_streamerId == streamerId && _approvedS3Key == approvedKey && _cachedBackground is not null)
                return;
        }

        try
        {
            using var objectResponse = await s3.GetObjectAsync(approvedKey, ct);
            await using var memory = new MemoryStream();
            await objectResponse.ResponseStream.CopyToAsync(memory, ct);
            lock (_lock)
            {
                _streamerId = streamerId;
                _approvedS3Key = approvedKey;
                _cachedBackground = new CachedStreamBackground(
                    memory.ToArray(),
                    approvedContentType,
                    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(approvedKey))));
            }
        }
        catch (AmazonServiceException ex)
        {
            logger.LogError(ex, "Unable to cache streamer background for streamer {StreamerId}", streamerId);
            Clear(streamerId);
        }
        catch (IOException ex)
        {
            logger.LogError(ex, "Unable to cache streamer background for streamer {StreamerId}", streamerId);
            Clear(streamerId);
        }
    }

    private void Clear(int? streamerId = null)
    {
        lock (_lock)
        {
            _streamerId = streamerId;
            if (streamerId is null)
                _activeStreamerName = null;
            _approvedS3Key = null;
            _cachedBackground = null;
        }
    }
}
