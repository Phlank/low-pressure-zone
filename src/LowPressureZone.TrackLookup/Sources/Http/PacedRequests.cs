using System.Net;
using LowPressureZone.TrackLookup.Lookup;

namespace LowPressureZone.TrackLookup.Sources.Http;

public static class PacedRequests
{
    public static Task<HttpResult> GetPacedAsync(this HttpClient http, Pacer pacer, string url, CancellationToken ct,
        IReadOnlyDictionary<string, string>? headers = null) =>
        http.SendPacedAsync(pacer, () => WithHeaders(new HttpRequestMessage(HttpMethod.Get, url), headers), ct);

    public static async Task<HttpResult> SendPacedAsync(this HttpClient http, Pacer pacer, Func<HttpRequestMessage> create, CancellationToken ct)
    {
        for (var attempt = 0; attempt < pacer.Tries; attempt++)
        {
            await pacer.WaitTurnAsync(ct);
            using var request = create();
            HttpResponseMessage response;
            try
            {
                response = await http.SendAsync(request, ct);
            }
            catch (OperationCanceledException e)
            {
                throw new SourceUnavailableException($"{request.RequestUri?.Host} unreachable: {e.Message}", e);
            }

            using (response)
            {
                if (response.StatusCode != HttpStatusCode.TooManyRequests)
                    return new HttpResult(response.StatusCode, await response.Content.ReadAsStringAsync(ct),
                        response.RequestMessage?.RequestUri);
                await pacer.SlowDownAsync(pacer.PauseFor(attempt, response.Headers.RetryAfter?.Delta));
            }
        }

        throw new SourceUnavailableException("rate-limiting requests");
    }

    public static HttpRequestMessage WithHeaders(HttpRequestMessage request, IReadOnlyDictionary<string, string>? headers)
    {
        foreach (var (name, value) in headers ?? new Dictionary<string, string>())
            request.Headers.TryAddWithoutValidation(name, value);
        return request;
    }
}