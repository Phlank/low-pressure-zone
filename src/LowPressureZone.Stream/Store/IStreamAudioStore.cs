namespace LowPressureZone.Stream.Store;

public interface IStreamAudioStore
{
    /// <summary>
    /// Captures a snippet of audio from the currently active stream mount and returns it as a byte array.
    /// <param name="length">The duration of the audio snippet to capture.</param>
    /// <param name="streamUrl">The URL of the stream to capture audio from. If null, the currently active stream mount is used.</param>
    /// <param name="ct">A cancellation token to cancel the operation.</param>
    /// </summary>
    Task<MemoryStream> GetStreamingAudioBytesAsync(TimeSpan length,
                                                   Uri streamUrl,
                                                   CancellationToken ct = default);
}