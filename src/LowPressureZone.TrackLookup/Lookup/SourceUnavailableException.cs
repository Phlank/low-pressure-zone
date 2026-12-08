namespace LowPressureZone.TrackLookup.Lookup;

public sealed class SourceUnavailableException(string message, Exception? inner = null) : Exception(message, inner);