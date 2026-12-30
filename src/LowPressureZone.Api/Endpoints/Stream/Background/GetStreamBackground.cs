using FastEndpoints;
using LowPressureZone.Stream.Status;

namespace LowPressureZone.Api.Endpoints.Stream.Background;

public sealed class GetStreamBackground(IStreamStatusService statusService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/stream/background");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var background = statusService.CachedBackground;
        if (background is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        HttpContext.Response.ContentType = background.ContentType;
        HttpContext.Response.Headers.CacheControl = "no-store";
        await HttpContext.Response.Body.WriteAsync(background.Bytes, ct);
    }
}
