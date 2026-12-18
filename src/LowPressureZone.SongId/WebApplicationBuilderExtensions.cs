using LowPressureZone.SongId.Clients;
using LowPressureZone.SongId.Clients.AcrCloud;
using LowPressureZone.SongId.Clients.AudD;
using LowPressureZone.SongId.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LowPressureZone.SongId;

public static class WebApplicationBuilderExtensions
{
    public static void AddSongId(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<AudDConfiguration>(builder.Configuration.GetSection(AudDConfiguration.Name));
        builder.Services.Configure<AcrCloudConfiguration>(builder.Configuration.GetSection(AcrCloudConfiguration.Name));

        var acrCloudConfig = builder.Configuration.GetSection(AcrCloudConfiguration.Name).Get<AcrCloudConfiguration>();
        if (!string.IsNullOrEmpty(acrCloudConfig?.Host) &&
            !string.IsNullOrEmpty(acrCloudConfig.AccessKey) &&
            !string.IsNullOrEmpty(acrCloudConfig.AccessSecret))
        {
            builder.Services.AddScoped<ISongIdClient, AcrCloudClient>();
            builder.Services.AddHttpClient(nameof(AcrCloudClient),
                                           client =>
                                           {
                                               client.BaseAddress = new Uri($"https://{acrCloudConfig.Host}");
                                               client.DefaultRequestHeaders.Add("Accept", "application/json");
                                           });
        }
        
        var audDConfig = builder.Configuration.GetSection(AudDConfiguration.Name).Get<AudDConfiguration>();
        if (!string.IsNullOrEmpty(audDConfig?.ApiToken))
        {
            builder.Services.AddScoped<ISongIdClient, AudDClient>();
            builder.Services.AddHttpClient(nameof(AudDClient),
                                           client =>
                                           {
                                               client.BaseAddress = new Uri("https://api.audd.io/");
                                               client.DefaultRequestHeaders.Add("Accept", "application/json");
                                           });
        }
    }
}