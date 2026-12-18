namespace LowPressureZone.SongId.Clients.AcrCloud;

public static class AcrCloudResponseMapper
{
    public static SongIdResult ToSongIdResult(AcrCloudResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        var music = response.Metadata.Music.Count > 0 ? response.Metadata.Music[0] : null;

        return new SongIdResult
        {
            Artist = music is null
                ? ""
                : string.Join(", ", music.Artists
                    .Select(artist => artist.Name)
                    .Where(name => !string.IsNullOrWhiteSpace(name))),
            Title = music?.Title ?? "",
            Album = music?.Album.Name ?? "",
            ReleaseDate = music?.ReleaseDate ?? "",
            Label = music?.Label ?? "",
            Timecode = music?.PlayOffsetMs.ToString() ?? "",
            Link = GetLink(music)
        };
    }

    public static SongIdResult Map(AcrCloudResponse response) => ToSongIdResult(response);

    private static string GetLink(AcrCloudResponseMusic? music)
    {
        if (music is null)
            return "";

        if (!string.IsNullOrWhiteSpace(music.ExternalMetadata.Youtube.Vid))
            return $"https://www.youtube.com/watch?v={music.ExternalMetadata.Youtube.Vid}";

        if (!string.IsNullOrWhiteSpace(music.ExternalMetadata.Spotify.Track.Id))
            return $"https://open.spotify.com/track/{music.ExternalMetadata.Spotify.Track.Id}";

        if (!string.IsNullOrWhiteSpace(music.ExternalMetadata.Deezer.Track.Id))
            return $"https://www.deezer.com/track/{music.ExternalMetadata.Deezer.Track.Id}";

        return "";
    }
}
