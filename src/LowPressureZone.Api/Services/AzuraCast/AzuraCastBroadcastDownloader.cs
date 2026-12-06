using FastEndpoints;
using LowPressureZone.Adapter.AzuraCast.Clients;
using LowPressureZone.Core;
using Results = LowPressureZone.Core.Results;

namespace LowPressureZone.Api.Services.AzuraCast;

[RegisterService<AzuraCastBroadcastDownloader>(LifeTime.Singleton)]
public class AzuraCastBroadcastDownloader(IAzuraCastClient azuraCastClient)
{
    public async Task<Result<string, string>> DownloadFileAsync(int broadcastId)
    {
        var externalBroadcastsResult = await azuraCastClient.GetBroadcastsAsync();
        if (externalBroadcastsResult.IsError)
            return Results.Err<string>("Unable to retrieve broadcasts from AzuraCast.");

        var externalBroadcast = externalBroadcastsResult.Value.FirstOrDefault(broadcast => broadcast.Id == broadcastId);
        if (externalBroadcast is null)
            return Results.Err<string>("Could not find broadcast.");

        if (string.IsNullOrEmpty(externalBroadcast.Recording?.DownloadUrl))
            return Results.Err<string>("Broadcast recording is not downloadable.");

        var downloadResult = await azuraCastClient.DownloadBroadcastFileAsync(externalBroadcast.Streamer!.Id, 
                                                                              externalBroadcast.Id);
        if (downloadResult.IsError)
            return Results.Err<string>("Could not retrieve download.");

        await using var webStream = await downloadResult.Value.ReadAsStreamAsync();
        var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            await using var fileWrite = File.OpenWrite(tempPath);
            await webStream.CopyToAsync(fileWrite);
        }
        catch
        {
            File.Delete(tempPath);
            throw;
        }
        
        return Results.Ok(tempPath);
    }
}