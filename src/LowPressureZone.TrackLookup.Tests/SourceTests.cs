using System.Net;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Bandcamp;
using LowPressureZone.TrackLookup.Sources.Beatport;
using LowPressureZone.TrackLookup.Sources.Discogs;
using LowPressureZone.TrackLookup.Sources.Http;
using LowPressureZone.TrackLookup.Sources.SoundCloud;
using LowPressureZone.TrackLookup.Sources.YouTube;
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

public class BandcampParserTests
{
    private const string SearchHtml = """
        <ul><li class="searchresult data-search">
          <div class="result-info">
            <div class="itemtype">TRACK</div>
            <div class="heading"><a href="https://x.bandcamp.com/track/thing?from=search">Thing</a></div>
            <div class="subhead">from The EP by Kahn</div>
            <div class="itemurl">x.bandcamp.com/track/thing</div>
            <div class="released">released March 3, 2024</div>
          </div></li></ul>
        """;

    [Fact]
    public void ParseSearch_ReadsTypeArtistAlbum()
    {
        var hit = BandcampParser.ParseSearch(SearchHtml).ShouldHaveSingleItem();
        hit.Type.ShouldBe("track");
        hit.Name.ShouldBe("Thing");
        hit.Url.ShouldBe("https://x.bandcamp.com/track/thing");
        hit.Artist.ShouldBe("Kahn");
        hit.Album.ShouldBe("The EP");
    }

    [Fact]
    public void ParseRelease_ReadsTracksFromPlayerData()
    {
        var html = """
            <html><head><script type="application/ld+json">{"@type":"MusicAlbum","name":"The EP","byArtist":{"name":"Kahn"},"datePublished":"07 Mar 2024 00:00:00 GMT"}</script></head>
            <body><div data-tralbum='{"trackinfo":[{"title":"Thing"},{"title":"Other","artist":"Neek"}]}'></div></body></html>
            """;
        var release = BandcampParser.ParseRelease(html, "https://x.bandcamp.com/album/the-ep");
        release.Artist.ShouldBe("Kahn");
        release.Year.ShouldBe("2024");
        release.Tracks.Select(t => t.Title).ShouldBe(["Thing", "Other"]);
        release.Tracks[1].Artist.ShouldBe("Neek");
    }

    [Fact]
    public void ParseRelease_FlagsPlaceholder()
    {
        var html = """<head><meta property="og:description" content="0 track album"></head><body></body>""";
        BandcampParser.ParseRelease(html, "https://x.bandcamp.com/album/p").Placeholder.ShouldBeTrue();
    }

}

public class SourceParsingTests
{
    [Fact]
    public void YouTube_ReadsVideos()
    {
        var html = """<script>var ytInitialData = {"a":[{"videoRenderer":{"videoId":"abc","title":{"runs":[{"text":"Kahn - Thing"}]},"ownerText":{"runs":[{"text":"Chan"}]}}}]};</script>""";
        var c = new YouTubeSource(new FakeFactory(), new Pacer(PaceOptions.None)).Parse(html).ShouldHaveSingleItem();
        (c.Name, c.Artists[0], c.Url).ShouldBe(("Kahn - Thing", "Chan", "https://www.youtube.com/watch?v=abc"));
    }

    [Fact]
    public void Beatport_ReadsTracksAndRemixers()
    {
        var html = """<script id="__NEXT_DATA__" type="application/json">{"p":{"results":[{"track_id":7,"track_name":"Thing","mix_name":"River Remix","artists":[{"artist_name":"Kahn"}],"remixers":[{"artist_name":"River"}],"slug":"thing"}]}}</script>""";
        var c = new BeatportSource(new FakeFactory(), new Pacer(PaceOptions.None)).Parse(html).ShouldHaveSingleItem();
        c.Name.ShouldBe("Thing (River Remix)");
        c.Artists.ShouldBe(["Kahn", "River"]);
        c.Url.ShouldBe("https://www.beatport.com/track/thing/7");
    }

    [Fact]
    public void SoundCloud_UsesUploaderAsArtist()
    {
        var json = """{"collection":[{"kind":"track","title":"Thing","permalink_url":"https://soundcloud.com/kahn/thing","user":{"username":"Kahn"}}]}""";
        var source = new SoundCloudSource(new FakeFactory(), new Pacer(PaceOptions.None), new SoundCloudConfiguration());
        source.Parse(json).ShouldHaveSingleItem().Artists.ShouldBe(["Kahn"]);
    }

    [Fact]
    public void Discogs_ReadsTracklist()
    {
        var json = """{"id":5,"title":"The EP","uri":"https://www.discogs.com/release/5","artists":[{"name":"Kahn"}],"tracklist":[{"type_":"track","title":"Thing"},{"type_":"heading","title":"Side A"}]}""";
        var source = new DiscogsSource(new FakeFactory(), new Pacer(PaceOptions.None), new DiscogsConfiguration { Token = "t" });
        var c = source.Parse(json).ShouldHaveSingleItem();
        (c.Name, c.Artists[0]).ShouldBe(("Thing", "Kahn"));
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

public class BandcampSourceTests
{
    [Fact]
    public async Task SearchSource_FindsTrackOnAlbum_AndStopsOnMatch()
    {
        const string search = """
            <li class="searchresult"><div class="result-info"><div class="itemtype">TRACK</div>
            <div class="heading"><a href="https://x.bandcamp.com/track/thing">Thing</a></div>
            <div class="subhead">from The EP by Kahn</div><div class="itemurl">x.bandcamp.com/track/thing</div></div></li>
            """;
        const string release = """<script type="application/ld+json">{"@type":"MusicRecording","name":"Thing","byArtist":{"name":"Kahn"},"inAlbum":{"name":"The EP","@id":"https://x.bandcamp.com/album/the-ep"}}</script>""";
        var handler = new FakeHandler(r => (HttpStatusCode.OK, r.RequestUri!.AbsolutePath.StartsWith("/search") ? search : release));
        var client = new BandcampClient(new FakeFactory(handler), new Pacer(PaceOptions.None));
        var service = new TrackLookupService([new BandcampSearchSource(client, new TrackMatcher())]);

        var result = await service.LookupAsync(new TrackQuery("Kahn", "Thing"), TestContext.Current.CancellationToken);

        result.Verdict.ShouldBe(MatchVerdict.Match);
        result.Candidate!.Url.ShouldBe("https://x.bandcamp.com/album/the-ep");
        handler.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public void AddTrackLookup_ResolvesService()
    {
        var services = new ServiceCollection();
        services.AddTrackLookup(o => { o.UseYouTube = true; o.Discogs.Token = "t"; });
        using var provider = services.BuildServiceProvider();
        provider.GetServices<ITrackSource>().Select(s => s.Name).ShouldBe(
            ["bandcamp-search", "soundcloud", "youtube", "discogs"]);
        provider.GetRequiredService<TrackLookupService>().ShouldNotBeNull();
    }
}
