namespace LowPressureZone.Stream.Status;

public sealed record CachedStreamBackground(byte[] Bytes, string ContentType, string Version);
