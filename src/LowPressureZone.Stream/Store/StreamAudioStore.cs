using FastEndpoints;
using FFMpegCore;
using FFMpegCore.Enums;
using FFMpegCore.Exceptions;
using FFMpegCore.Pipes;
using Microsoft.Extensions.Logging;

namespace LowPressureZone.Stream.Store;

[RegisterService<IStreamAudioStore>(LifeTime.Singleton)]
public sealed class StreamAudioStore(ILogger<StreamAudioStore> logger) : IStreamAudioStore
{
    public async Task<MemoryStream> GetStreamingAudioBytesAsync(TimeSpan length,
                                                                 Uri streamUrl,
                                                                 CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var output = new MemoryStream();
        try
        {
            var result = await FFMpegArguments
                               .FromUrlInput(streamUrl,
                                             options => options.WithCustomArgument("-rw_timeout 30000000"))
                               .OutputToPipe(new StreamPipeSink(output),
                                             options => options.WithCustomArgument("-map 0:a:0")
                                                               .WithDuration(length)
                                                               .WithAudioCodec(AudioCodec.LibMp3Lame)
                                                               .ForceFormat("mp3")
                                                               .WithoutMetadata())
                               .NotifyOnProgress(progress => _ = progress)
                               .CancellableThrough(ct)
                               .ProcessAsynchronously(cancellationToken: ct);

            if (!result.Success || output.Length == 0)
                throw new InvalidOperationException("Failed to capture audio from the stream");

            return output;
        }
        catch (FFMpegException ex)
        {
            logger.LogError(ex, "FFMpeg failed while capturing stream audio from URL {StreamUrl}.", streamUrl);
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error while capturing stream audio from URL {StreamUrl}.", streamUrl);
            throw;
        }
    }
}