using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Bandcamp;
using LowPressureZone.TrackLookup.Sources.Beatport;
using LowPressureZone.TrackLookup.Sources.Discogs;
using LowPressureZone.TrackLookup.Sources.Http;
using LowPressureZone.TrackLookup.Sources.SoundCloud;
using LowPressureZone.TrackLookup.Sources.YouTube;
using Microsoft.Extensions.DependencyInjection;

namespace LowPressureZone.TrackLookup;

public static class TrackLookupServiceCollectionExtensions
{
    private const string BrowserUserAgent =
        "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0 Safari/537.36";

    /// <summary>
    /// Registers <see cref="TrackLookupService"/> and the enabled sources. Order is the lookup order:
    /// Bandcamp search, Beatport, SoundCloud, YouTube, Discogs.
    /// Sources share one <see cref="IHttpClientFactory"/> client; each site has one keyed, shared <see cref="Pacer"/>.
    /// </summary>
    public static IServiceCollection AddTrackLookup(this IServiceCollection services, Action<TrackLookupConfiguration>? configure = null)
    {
        var options = new TrackLookupConfiguration();
        configure?.Invoke(options);

        foreach (var site in Sites.All)
            services.AddKeyedSingleton(site, new Pacer(PaceFor(site)));
        services.AddHttpClient(Sites.HttpClientName, c =>
        {
            c.DefaultRequestHeaders.UserAgent.ParseAdd(BrowserUserAgent);
            c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
            c.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddSingleton<TrackMatcher>();
        services.AddSingleton(sp => new TrackLookupService(
            sp.GetServices<ITrackSource>(), sp.GetRequiredService<TrackMatcher>()));

        if (options.UseBandcamp)
        {
            services.AddSingleton(sp => new BandcampClient(Factory(sp), PacerFor(sp, Sites.Bandcamp)));
            services.AddSingleton<ITrackSource>(sp => new BandcampSearchSource(
                sp.GetRequiredService<BandcampClient>(), sp.GetRequiredService<TrackMatcher>()));
        }

        if (options.UseBeatport)
            services.AddSingleton<ITrackSource, BeatportSource>(sp => new BeatportSource(Factory(sp), PacerFor(sp, Sites.Beatport)));
        if (options.UseSoundCloud)
            services.AddSingleton<ITrackSource>(sp => new SoundCloudSource(Factory(sp), PacerFor(sp, Sites.SoundCloud), options.SoundCloud));
        if (options.UseYouTube)
            services.AddSingleton<ITrackSource>(sp => new YouTubeSource(Factory(sp), PacerFor(sp, Sites.YouTube)));
        if (options.UseDiscogs)
            services.AddSingleton<ITrackSource>(sp => new DiscogsSource(Factory(sp), PacerFor(sp, Sites.Discogs), options.Discogs));
        return services;
    }

    private static PaceOptions PaceFor(string site) => site switch
    {
        Sites.SoundCloud => new(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(30), 3),
        Sites.Beatport => new(TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(12), TimeSpan.FromSeconds(30), 3),
        Sites.Discogs => new(TimeSpan.FromSeconds(1.1), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), 3),
        _ => PaceOptions.Polite
    };

    private static IHttpClientFactory Factory(IServiceProvider sp) => sp.GetRequiredService<IHttpClientFactory>();

    private static Pacer PacerFor(IServiceProvider sp, string site) => sp.GetRequiredKeyedService<Pacer>(site);
}
