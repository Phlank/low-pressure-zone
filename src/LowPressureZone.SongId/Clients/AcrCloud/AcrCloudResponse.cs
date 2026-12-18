using System.Text.Json;
using System.Text.Json.Serialization;

namespace LowPressureZone.SongId.Clients.AcrCloud;

public class AcrCloudResponse
{
    public AcrCloudResponseMetadata? Metadata { get; set; }

    [JsonPropertyName("result_type")]
    public int ResultType { get; set; }

    public required AcrCloudResponseStatus Status { get; set; }
}

public class AcrCloudResponseMetadata
{
    [JsonPropertyName("timestamp_utc")]
    public string TimestampUtc { get; set; } = "";

    public List<AcrCloudResponseMusic> Music { get; set; } = [];

    [JsonPropertyName("custom_files")]
    public List<AcrCloudResponseCustomFile> CustomFiles { get; set; } = [];
}

public class AcrCloudResponseMusic
{
    [JsonPropertyName("db_begin_time_offset_ms")]
    public int DbBeginTimeOffsetMs { get; set; }

    [JsonPropertyName("db_end_time_offset_ms")]
    public int DbEndTimeOffsetMs { get; set; }

    [JsonPropertyName("sample_begin_time_offset_ms")]
    public int SampleBeginTimeOffsetMs { get; set; }

    [JsonPropertyName("sample_end_time_offset_ms")]
    public int SampleEndTimeOffsetMs { get; set; }

    [JsonPropertyName("play_offset_ms")]
    public int PlayOffsetMs { get; set; }

    public List<AcrCloudResponseArtist> Artists { get; set; } = [];
    public AcrCloudResponseLyrics Lyrics { get; set; } = new();
    public string Acrid { get; set; } = "";
    public AcrCloudResponseAlbum Album { get; set; } = new();

    [JsonPropertyName("rights_claim")]
    public List<AcrCloudResponseRightsClaim> RightsClaims { get; set; } = [];

    [JsonPropertyName("external_ids")]
    public AcrCloudResponseExternalIds ExternalIds { get; set; } = new();

    [JsonPropertyName("result_from")]
    public int ResultFrom { get; set; }

    public AcrCloudResponseContributors Contributors { get; set; } = new();
    public string Title { get; set; } = "";
    public List<AcrCloudResponseLanguage> Langs { get; set; } = [];
    public string Language { get; set; } = "";

    [JsonPropertyName("duration_ms")]
    public int DurationMs { get; set; }

    public string Label { get; set; } = "";

    [JsonPropertyName("external_metadata")]
    public AcrCloudResponseExternalMetadata ExternalMetadata { get; set; } = new();

    public int Score { get; set; }
    public List<AcrCloudResponseGenre> Genres { get; set; } = [];

    [JsonPropertyName("release_date")]
    public string ReleaseDate { get; set; } = "";

    [JsonPropertyName("release_by_territories")]
    public List<AcrCloudResponseReleaseByTerritory> ReleaseByTerritories { get; set; } = [];
}

public class AcrCloudResponseArtist
{
    public string Name { get; set; } = "";
    public List<AcrCloudResponseLanguage> Langs { get; set; } = [];
}

public class AcrCloudResponseLanguage
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public class AcrCloudResponseLyrics
{
    public List<string> Copyrights { get; set; } = [];
}

public class AcrCloudResponseAlbum
{
    public string Name { get; set; } = "";
    public List<AcrCloudResponseLanguage> Langs { get; set; } = [];
}

public class AcrCloudResponseRightsClaim
{
    public AcrCloudResponseDistributor Distributor { get; set; } = new();

    [JsonPropertyName("rights_owners")]
    public List<AcrCloudResponseRightsOwner> RightsOwners { get; set; } = [];

    [JsonPropertyName("rights_claim_policy")]
    public string RightsClaimPolicy { get; set; } = "";

    public List<string> Territories { get; set; } = [];
}

public class AcrCloudResponseDistributor
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
}

public class AcrCloudResponseRightsOwner
{
    public string Name { get; set; } = "";

    [JsonPropertyName("share_percentage")]
    public decimal SharePercentage { get; set; }
}

public class AcrCloudResponseExternalIds
{
    public string Iswc { get; set; } = "";
    public string Isrc { get; set; } = "";
    public string Upc { get; set; } = "";
}

public class AcrCloudResponseContributors
{
    public List<string> Composers { get; set; } = [];
    public List<string> Lyricists { get; set; } = [];
}

public class AcrCloudResponseExternalMetadata
{
    [JsonPropertyName("musicbrainz")]
    public List<AcrCloudResponseMusicbrainz> Musicbrainz { get; set; } = [];

    public AcrCloudResponseDeezer Deezer { get; set; } = new();
    public AcrCloudResponseSpotify Spotify { get; set; } = new();

    [JsonPropertyName("musicstory")]
    public AcrCloudResponseMusicstory Musicstory { get; set; } = new();

    public AcrCloudResponseYoutube Youtube { get; set; } = new();
}

public class AcrCloudResponseMusicbrainz
{
    public AcrCloudResponseTrack Track { get; set; } = new();
}

public class AcrCloudResponseTrack
{
    public string Id { get; set; } = "";
}

public class AcrCloudResponseDeezer
{
    public AcrCloudResponseTrack Track { get; set; } = new();
    public List<AcrCloudResponseTrack> Artists { get; set; } = [];
    public AcrCloudResponseTrack Album { get; set; } = new();
}

public class AcrCloudResponseSpotify
{
    public AcrCloudResponseTrack Track { get; set; } = new();
    public List<AcrCloudResponseTrack> Artists { get; set; } = [];
    public AcrCloudResponseTrack Album { get; set; } = new();
}

public class AcrCloudResponseMusicstory
{
    public AcrCloudResponseTrack Track { get; set; } = new();
    public AcrCloudResponseTrack Album { get; set; } = new();
}

public class AcrCloudResponseYoutube
{
    public string Vid { get; set; } = "";
}

public class AcrCloudResponseGenre
{
    public string Name { get; set; } = "";
}

public class AcrCloudResponseReleaseByTerritory
{
    public List<string> Territories { get; set; } = [];

    [JsonPropertyName("release_date")]
    public string ReleaseDate { get; set; } = "";
}

public class AcrCloudResponseCustomFile
{
    public string Acrid { get; set; } = "";
    public string Title { get; set; } = "";

    [JsonPropertyName("bucket_id")]
    public int BucketId { get; set; }

    [JsonPropertyName("duration_ms")]
    public int DurationMs { get; set; }

    [JsonPropertyName("db_begin_time_offset_ms")]
    public int DbBeginTimeOffsetMs { get; set; }

    [JsonPropertyName("db_end_time_offset_ms")]
    public int DbEndTimeOffsetMs { get; set; }

    [JsonPropertyName("sample_begin_time_offset_ms")]
    public int SampleBeginTimeOffsetMs { get; set; }

    [JsonPropertyName("sample_end_time_offset_ms")]
    public int SampleEndTimeOffsetMs { get; set; }

    [JsonPropertyName("key1")]
    public string Key1 { get; set; } = "";

    [JsonPropertyName("key2")]
    public string Key2 { get; set; } = "";

    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalProperties { get; set; } = [];
}

public class AcrCloudResponseStatus
{
    [JsonPropertyName("msg")]
    public string Message { get; set; } = "";

    public string Version { get; set; } = "";
    public int Code { get; set; }
}