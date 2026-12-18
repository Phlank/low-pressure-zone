using System.Security.Cryptography;
using System.Text;
using LowPressureZone.Core;
using LowPressureZone.SongId.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LowPressureZone.SongId.Clients.AcrCloud;

public class AcrCloudClient(
    IHttpClientFactory clientFactory,
    IOptions<AcrCloudConfiguration> config,
    ILogger<AcrCloudClient> logger) : ISongIdClient
{
    private readonly string _accessKey = config.Value.AccessKey;
    private readonly string _accessSecret = config.Value.AccessSecret;
    private readonly string _timeStamp = DateTimeOffset.UtcNow.Ticks.ToString();
    private const string Method = "POST";
    private const string DataType = "audio";
    private const string Endpoint = "/v1/identify";
    private const string SignatureVersion = "1";

    private HttpClient Client => clientFactory.CreateClient(nameof(AcrCloudClient));

    private string Signature
    {
        get
        {
            var signatureString = string.Join('\n',
                                              Method,
                                              Endpoint,
                                              _accessKey,
                                              DataType,
                                              SignatureVersion,
                                              _timeStamp);
            var signatureBytes = Encoding.UTF8.GetBytes(signatureString);
            var hmac = new HMACSHA1(Encoding.UTF8.GetBytes(_accessSecret));
            var hash = hmac.ComputeHash(signatureBytes);
            return Convert.ToBase64String(hash);
        }
    }

    private MultipartFormDataContent GetFormContent(byte[] audio, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var formData = new MultipartFormDataContent();
        formData.Add(new StringContent(_accessKey), "\"access_key\"");
        formData.Add(new StringContent(_timeStamp), "\"timestamp\"");
        formData.Add(new StringContent(Signature), "\"signature\"");
        formData.Add(new StringContent(DataType), "\"data_type\"");
        formData.Add(new StringContent(SignatureVersion), "\"signature_version\"");
        formData.Add(new StringContent(audio.Length.ToString()), "\"sample_bytes\"");

        var audioContent = new ByteArrayContent(audio, 0, audio.Length);
        audioContent.Headers.Add("Content-Type", "application/octet-stream");
        formData.Add(audioContent, "\"sample\"");
        return formData;
    }

    public async Task<Result<SongIdResult, string>> IdentifySongAsync(byte[] audio, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var content = GetFormContent(audio, ct);
        var response = await Client.PostAsync(Endpoint, content, ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("ACRCloud API request failed with status code {StatusCode} and reason {ReasonPhrase}",
                            response.StatusCode,
                            response.ReasonPhrase);
            return Results.Err<SongIdResult>(Errors.VendorIssue);
        }

        var responseBody = await response.Content.ReadFromJsonAsync<AcrCloudResponse>(cancellationToken: ct);
        if (responseBody is null)
        {
            logger.LogError("ACRCloud API response body is null.");
            return Results.Err<SongIdResult>(Errors.VendorIssue);
        }

        if (responseBody.Status.Code != 0)
        {
            logger.LogError("ACRCloud API request failed with status code {StatusCode} and message {StatusMessage}",
                            responseBody.Status.Code,
                            responseBody.Status.Message);
            return Results.Err<SongIdResult>(Errors.UnableToIdentifySong);
        }

        return Results.Ok(AcrCloudResponseMapper.Map(responseBody));
    }
}