using FastEndpoints;
using LowPressureZone.Identity.Extensions;
using LowPressureZone.Infrastructure;
using LowPressureZone.Infrastructure.Configuration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Minerals.StringCases;
using Quartz;
using tusdotnet;
using tusdotnet.Models;
using tusdotnet.Models.Expiration;
using tusdotnet.Stores;

namespace LowPressureZone.Api.Extensions;

public static class WebApplicationExtensions
{
    extension(WebApplication app)
    {
        public void AddQuartzDashboardIfDevelopment()
        {
            if (app.Environment.IsDevelopment())
            {
                app.MapQuartzDashboard("/quartz-dashboard").AllowAnonymous();
            }
        }

        public void UseLpzFastEndpoints() =>
            app.UseFastEndpoints(config =>
            {
                config.Endpoints.RoutePrefix = "api";
                config.Errors.ResponseBuilder = (failures, ctx, statusCode) =>
                {
                    return new ValidationProblemDetails(failures
                                                        .GroupBy(failure =>
                                                                     (failure.PropertyName ?? "none").ToCamelCase())
                                                        .ToDictionary(failureGrouping => failureGrouping.Key,
                                                                      failureGrouping => failureGrouping
                                                                                         .Select(failure => failure
                                                                                                     .ErrorMessage)
                                                                                         .ToArray()))
                    {
                        Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                        Title = "One or more validation errors occurred.",
                        Status = statusCode,
                        Instance = ctx.Request.Path,
                        Extensions =
                        {
                            {
                                "traceId", ctx.TraceIdentifier
                            }
                        }
                    };
                };
                config.Endpoints.Configurator = endpoints => { endpoints.Throttle(60, 60); };
                config.Errors.ProducesMetadataType = typeof(ValidationProblemDetails);
            });

        public void MapTusEndpoints() =>
            app.MapTus("/api/uploads",
                       context =>
                       {
                           try
                           {
                               var user = context.User;
                               var config = context.RequestServices.GetRequiredService<IOptions<UploadsConfiguration>>()
                                                   .Value;
                               var uploadPath = Path.Combine(config.UploadLocation,
                                                             user.GetIdOrDefault().ToString());

                               Directory.CreateDirectory(uploadPath);

                               return Task.FromResult(new DefaultTusConfiguration
                               {
                                   Store = new TusDiskStore(uploadPath),
                                   MaxAllowedUploadSizeInBytesLong = config.MaxUploadSize,
                                   Expiration = new AbsoluteExpiration(TimeSpan.FromHours(48))
                               });
                           }
                           catch (Exception exception)
                           {
                               return Task.FromException<DefaultTusConfiguration>(exception);
                           }
                       })
               .RequireAuthorization();
    }
}