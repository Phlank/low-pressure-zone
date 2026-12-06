using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Adapter.AzuraCast.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LowPressureZone.Adapter.AzuraCast.Extensions;

public static class AzuraCastWebApplicationBuilderExtensions
{
    public static void AddAzuraCast(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<AzuraCastClientConfiguration>(builder.Configuration
                                                                        .GetSection(AzuraCastClientConfiguration.Name));
        builder.Services.AddHttpClient("AzuraCastHttpClient", (services, client) =>
        {
            var configuration = services.GetRequiredService<IOptions<AzuraCastClientConfiguration>>().Value;
            client.BaseAddress = configuration.ApiUrl;
            client.DefaultRequestHeaders.Add("X-API-Key", configuration.ApiKey);
        });
        builder.Services.AddSingleton<IAzuraCastClient, AzuraCastClient>();
    }
}
