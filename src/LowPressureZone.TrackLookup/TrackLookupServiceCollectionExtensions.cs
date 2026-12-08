using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Http;
using LowPressureZone.TrackLookup.Sources.SoundCloud;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LowPressureZone.TrackLookup;

public static class TrackLookupServiceCollectionExtensions
{
    private const string BrowserUserAgent =
        "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0 Safari/537.36";

    /// <summary>
    /// Registers <see cref="TrackLookupService"/> and the enabled sources. Order is the lookup order:
    /// SoundCloud. A new source is an <see cref="ITrackSource"/> registered here.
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

        services.AddSingleton(Options.Create(options.SoundCloud));

        services.AddSingleton<TrackMatcher>();
        services.AddSingleton<TrackLookupService>();

        if (options.UseSoundCloud) services.AddSingleton<ITrackSource, SoundCloudSource>();
        return services;
    }

    private static PaceOptions PaceFor(string site) => site switch
    {
        Sites.SoundCloud => new(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(30), 3),
        _ => PaceOptions.Polite
    };
}
