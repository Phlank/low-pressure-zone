using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;
using LowPressureZone.TrackLookup.Sources.Http;
using LowPressureZone.TrackLookup.Sources.SoundCloud;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

namespace LowPressureZone.TrackLookup;

public static class TrackLookupWebApplicationBuilderExtensions
{
    private const string BrowserUserAgent =
        "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0 Safari/537.36";

    /// <summary>
    /// Registers <see cref="TrackLookupService"/> and the enabled sources. Order is the lookup order:
    /// SoundCloud. A new source is an <see cref="ITrackSource"/> registered here.
    /// Sources share one <see cref="IHttpClientFactory"/> client; each site has one keyed, shared <see cref="Pacer"/>.
    /// </summary>
    public static void AddTrackLookup(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<TrackLookupConfiguration>(builder.Configuration.GetSection(TrackLookupConfiguration.Name));

        foreach (var site in Sites.All)
            builder.Services.AddKeyedSingleton(site, new Pacer(PaceFor(site)));
        
        builder.Services.AddHttpClient(Sites.HttpClientName, c =>
        {
            c.DefaultRequestHeaders.UserAgent.ParseAdd(BrowserUserAgent);
            c.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
            c.Timeout = TimeSpan.FromSeconds(30);
        });

        builder.Services.AddSingleton<TrackMatcher>();
        builder.Services.AddSingleton<TrackLookupService>();

        var options = builder.Configuration.GetSection("TrackLookup").Get<TrackLookupConfiguration>();
        if (options is not null)
        {
            if (options.UseSoundCloud) builder.Services.AddSingleton<ITrackSource, SoundCloudSource>();
        }
    }

    private static PaceOptions PaceFor(string site) => site switch
    {
        Sites.SoundCloud => new(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(30), 3),
        _ => PaceOptions.Polite
    };
}
