using LowPressureZone.Core;

namespace LowPressureZone.SongId.Clients;

public interface ISongIdClient
{
    /// <summary>
    /// Identifies a song from the provided audio bytes using the configured song identification service.
    /// </summary>
    /// <param name="audio">The audio bytes of the song to identify.</param>
    /// <param name="ct">A cancellation token.</param>
    /// <returns>A result containing the identified song or an error message.</returns>
    public Task<Result<SongIdResult, string>> IdentifySongAsync(byte[] audio, CancellationToken ct = default);
}