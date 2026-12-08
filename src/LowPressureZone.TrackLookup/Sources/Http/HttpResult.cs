using System.Net;

namespace LowPressureZone.TrackLookup.Sources.Http;

public sealed record HttpResult(HttpStatusCode Status, string Body, Uri? FinalUri)
{
    public bool Ok => Status == HttpStatusCode.OK;
}