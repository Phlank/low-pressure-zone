using LowPressureZone.Core;
using LowPressureZone.SongId.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LowPressureZone.SongId.Clients.AudD;

public class AudDClient(
    IHttpClientFactory httpClientFactory,
    IOptions<AudDConfiguration> cfg,
    ILogger<AudDClient> logger) : ISongIdClient
{
    private HttpClient Client => httpClientFactory.CreateClient(nameof(AudDClient));

    public async Task<Result<SongIdResult, string>> IdentifySongAsync(byte[] audio, CancellationToken ct = default)
    {
        using var formData = CreateMultipartFormDataContent(audio);
        var response = await Client.PostAsync("", formData, ct);
        if (!response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync(ct);
            logger.LogError("AudD API request failed with status code {StatusCode} and reason {ReasonPhrase} and content {Content}",
                            response.StatusCode,
                            response.ReasonPhrase,
                            content);
            return Results.Err<SongIdResult>(Errors.VendorIssue);
        }

        var result = await response.Content.ReadFromJsonAsync<AudDResponse>(cancellationToken: ct);
        if (result is null || result.Status != "success")
        {
            var responseBody = await response.Content.ReadAsStringAsync(ct);
            logger.LogError("AudD API request returned incorrect response. Response body: {ResponseBody}",
                            responseBody);
            return Results.Err<SongIdResult>(Errors.VendorIssue);
        }

        if (result.Result is null)
        {
            return Results.Err<SongIdResult>(Errors.UnableToIdentifySong);
        }

        return Results.Ok(new SongIdResult
        {
            Artist = result.Result.Artist ?? "",
            Title = result.Result.Title ?? "",
            Album = result.Result.Album ?? "",
            ReleaseDate = result.Result.ReleaseDate ?? "",
            Label = result.Result.Label ?? "",
            Timecode = result.Result.Timecode ?? "",
            Link = result.Result.SongLink ?? "",
        });
    }

    private MultipartFormDataContent CreateMultipartFormDataContent(byte[] audio)
    {
        var formData = new MultipartFormDataContent();
        formData.Add(new StringContent(cfg.Value.ApiToken), "api_token");
        var audioContent = new ByteArrayContent(audio);
        audioContent.Headers.ContentType = new("application/octet-stream");
        formData.Add(audioContent, "file", "audio.bin");
        return formData;
    }
}