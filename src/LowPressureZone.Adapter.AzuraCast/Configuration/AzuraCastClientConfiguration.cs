namespace LowPressureZone.Adapter.AzuraCast.Configuration;

public sealed class AzuraCastClientConfiguration
{
    public const string Name = "AzuraCastClient";

    public required Uri ApiUrl { get; init; }
    public required string ApiKey { get; init; }
    public required string StationId { get; init; }
}