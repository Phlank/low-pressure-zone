using Microsoft.Extensions.Options;
using System.Net;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Http;
using LowPressureZone.TrackLookup.Sources.SoundCloud;
using Microsoft.Extensions.DependencyInjection;

namespace LowPressureZone.TrackLookup.Tests;

internal sealed class FakeFactory(HttpMessageHandler? handler = null) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
}

internal sealed class FakeHandler(Func<HttpRequestMessage, (HttpStatusCode, string)> respond) : HttpMessageHandler
{
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Requests.Add(request.RequestUri!.ToString());
        var (status, body) = respond(request);
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body), RequestMessage = request });
    }
}

public class SourceParsingTests
{
    [Fact]
    public void SoundCloud_UsesUploaderAsArtist()
    {
        var json = """{"collection":[{"kind":"track","title":"Thing","permalink_url":"https://soundcloud.com/kahn/thing","user":{"username":"Kahn"}}]}""";
        var source = new SoundCloudSource(new FakeFactory(), new Pacer(PaceOptions.None), Options.Create(new TrackLookupConfiguration()));
        source.Parse(json).ShouldHaveSingleItem().Artists.ShouldBe(["Kahn"]);
    }

}

public class PacedRequestsTests
{
    private static readonly PaceOptions Fast = new(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.FromMilliseconds(1), 3);

    [Fact]
    public async Task Retries429ThenSucceeds()
    {
        var calls = 0;
        var handler = new FakeHandler(_ => ++calls < 3 ? (HttpStatusCode.TooManyRequests, "") : (HttpStatusCode.OK, "ok"));
        var result = await new HttpClient(handler).GetPacedAsync(new Pacer(Fast), "https://x.test/", TestContext.Current.CancellationToken);
        result.Body.ShouldBe("ok");
        calls.ShouldBe(3);
    }

    [Fact]
    public async Task Persistent429_MeansSourceUnavailable()
    {
        var handler = new FakeHandler(_ => (HttpStatusCode.TooManyRequests, ""));
        await Should.ThrowAsync<SourceUnavailableException>(() =>
            new HttpClient(handler).GetPacedAsync(new Pacer(Fast), "https://x.test/", TestContext.Current.CancellationToken));
    }
}

