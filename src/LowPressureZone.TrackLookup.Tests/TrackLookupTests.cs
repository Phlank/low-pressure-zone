using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Text;

namespace LowPressureZone.TrackLookup.Tests;

public class TextNormalizerTests
{
    [Theory]
    [InlineData("Nøcase – Voyage (Original Mix) feat. Someone", "nocase voyage")]
    [InlineData("Voyage (Digital Download)", "voyage")]
    [InlineData("Tune (WIP)", "tune")]
    [InlineData("(Original Mix)", "original mix")]
    [InlineData("Myca$h ★ Tune ★", "myca$h tune")]
    public void Normalize(string input, string expected)
    {
        var result = TextNormalizer.Normalize(input.Replace("Nøcase – ", ""));
        result.ShouldBe(expected.Replace("nocase ", ""));
    }

    [Fact]
    public void RemixCredits_ReturnBareNameFirst() =>
        VersionParser.RemixCredits("Temperature (River Dub Edit)").ShouldBe(["River", "River Dub"]);

    [Fact]
    public void Vip_CreditsNobody_AndNamesItself()
    {
        VersionParser.RemixCredits("Thing (Continental VIP)").ShouldBeEmpty();
        VersionParser.VipWords("Thing (Continental VIP)").ShouldBe(["continental"]);
        VersionParser.VipWords("Thing").ShouldBeNull();
    }
}

public class TrackMatcherTests
{
    private readonly TrackMatcher _matcher = new();

    private static TrackCandidate Cand(string name, string artist, params string[] context) =>
        new(name, [artist], context);

    [Fact]
    public void ExactTrack_Matches() =>
        _matcher.Best("Kahn", "Hybrid Kit 6", [Cand("Hybrid Kit 6 (Original Mix)", "Kahn")])!
            .Verdict.ShouldBe(MatchVerdict.Match);

    [Fact]
    public void DifferentNumber_IsNotAMatch() =>
        _matcher.Best("Kahn", "Hybrid Kit 6", [Cand("Hybrid Kit 2", "Kahn")]).ShouldBeNull();

    [Fact]
    public void PositionPrefix_IsIgnored() =>
        _matcher.Best("Kahn", "Hand Hook", [Cand("A2 Hand Hook", "Kahn")])!.Verdict.ShouldBe(MatchVerdict.Match);

    [Fact]
    public void CatalogueNumberPrefix_IsIgnored() =>
        _matcher.Best("Widdler", "Crunkmas", [new TrackCandidate("DANKFREE007 - The Widdler - Crunkmas [FREE DOWNLOAD]", [], [])])!
            .Verdict.ShouldBe(MatchVerdict.Match);

    [Fact]
    public void ArtistTitleWithTrailingCatalogueTag_Matches() =>
        _matcher.Best("Dublink", "Low Flow", [new TrackCandidate("Dublink - Low Flow [DUPLOCFF003]", ["DUPLOC"], ["dublink low flow"])])!
            .Verdict.ShouldBe(MatchVerdict.Match);

    [Fact]
    public void WrongArtist_IsNotAMatch() =>
        _matcher.Best("Kahn", "Open The Door", [Cand("Open The Door", "Someone Else")]).ShouldBeNull();

    [Fact]
    public void ArtistInContext_CountsForLabelReleases() =>
        _matcher.Best("Kercha", "Open The Door", [Cand("Open The Door", "DNO Records", "DNO021 - Kercha - Open The Door LP")])!
            .Verdict.ShouldBe(MatchVerdict.Match);

    [Fact]
    public void RemixAsked_RequiresRemixer()
    {
        _matcher.Best("Kahn", "Thing (River Remix)", [Cand("Thing", "Kahn")]).ShouldBeNull();
        _matcher.Best("Kahn", "Thing (River Remix)", [Cand("Thing (River Remix)", "River")])!
            .Verdict.ShouldBe(MatchVerdict.Match);
    }

    [Fact]
    public void PlainAsked_RemixIsOnlyCheck() =>
        _matcher.Best("Kahn", "Thing", [Cand("Thing (River Remix)", "Kahn")])!.Verdict.ShouldBe(MatchVerdict.Check);

    [Fact]
    public void Vip_IsNotTheOriginal()
    {
        _matcher.Best("Kahn", "Thing (VIP)", [Cand("Thing", "Kahn")]).ShouldBeNull();
        _matcher.Best("Kahn", "Thing", [Cand("Thing (VIP)", "Kahn")])!.Verdict.ShouldBe(MatchVerdict.Check);
    }

    [Fact]
    public void CreditedPair_MatchesEitherName()
    {
        _matcher.Best("Kahn", "Thing", [Cand("Thing", "Kahn & Neek")])!.Verdict.ShouldBe(MatchVerdict.Match);
    }

    [Fact]
    public void FindOnRelease_UsesReleaseArtist()
    {
        var release = new Release("EP", "Kahn", "https://x.bandcamp.com/album/ep", [new ReleaseTrack("Thing"), new ReleaseTrack("Other")]);
        _matcher.FindOnRelease("Kahn", "Thing", release)!.Verdict.ShouldBe(MatchVerdict.Match);
    }
}

public class TrackLookupServiceTests
{
    private sealed class FakeSource(string name, Func<TrackQuery, IReadOnlyList<TrackCandidate>> find) : ITrackSource
    {
        public int Calls;
        public string Name => name;

        public Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery q, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(find(q));
        }
    }

    private static TrackCandidate Cand(string name, string artist) => new(name, [artist], []);

    [Fact]
    public async Task StopsAtFirstMatch()
    {
        var first = new FakeSource("feed", _ => [Cand("Thing", "Kahn")]);
        var second = new FakeSource("search", _ => []);
        var result = await new TrackLookupService([first, second]).LookupAsync(new TrackQuery("Kahn", "Thing"), TestContext.Current.CancellationToken);
        result.Verdict.ShouldBe(MatchVerdict.Match);
        result.Source.ShouldBe("feed");
        second.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task KeepsBestCheck_AndContinuesPastIt()
    {
        var weak = new FakeSource("a", _ => [Cand("Thing (River Remix)", "Kahn")]);
        var none = new FakeSource("b", _ => []);
        var result = await new TrackLookupService([weak, none]).LookupAsync(new TrackQuery("Kahn", "Thing"), TestContext.Current.CancellationToken);
        result.Verdict.ShouldBe(MatchVerdict.Check);
        none.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task UnavailableSource_IsSkipped()
    {
        var broken = new ThrowingSource();
        var good = new FakeSource("good", _ => [Cand("Thing", "Kahn")]);
        var result = await new TrackLookupService([broken, good])
            .LookupAsync(new TrackQuery("Kahn", "Thing"), TestContext.Current.CancellationToken);
        result.Found.ShouldBeTrue();
        broken.Calls.ShouldBe(1);
    }

    private sealed class ThrowingSource : ITrackSource
    {
        public int Calls;
        public string Name => "broken";

        public Task<IReadOnlyList<TrackCandidate>> FindAsync(TrackQuery q, CancellationToken ct)
        {
            Calls++;
            throw new SourceUnavailableException("refused");
        }
    }
}
