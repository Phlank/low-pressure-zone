namespace LowPressureZone.TrackLookup.Sources.Http;

/// <param name="Gap">Normal minimum gap between requests.</param>
/// <param name="MaxGap">The gap never widens beyond this after pauses.</param>
/// <param name="Backoff">First pause after a refusal; doubles each retry.</param>
/// <param name="Tries">Attempts per request before giving up.</param>
public sealed record PaceOptions(TimeSpan Gap, TimeSpan MaxGap, TimeSpan Backoff, int Tries)
{
    public static PaceOptions Polite { get; } = new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(30), 6);
    public static PaceOptions None { get; } = new(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 1);
}

/// <summary>
/// Timing only, with no knowledge of HTTP: callers take a turn before each request, and report a pause when
/// the site asks them to slow down. Share one instance per site so every caller of that site keeps one pace.
/// </summary>
public sealed class Pacer(PaceOptions options)
{
    private const double GapWidening = 1.6;
    private const double GapRecovery = 0.97;
    private static readonly TimeSpan MaxPause = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan MaxSleep = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTime _next = DateTime.MinValue;
    private TimeSpan _gap = options.Gap;

    public int Tries => options.Tries;

    /// <summary>Waits until the next request may be made, then reserves the following slot.</summary>
    public async Task WaitTurnAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            while (_next - DateTime.UtcNow is { Ticks: > 0 } delay)
                await Task.Delay(delay < MaxSleep ? delay : MaxSleep, ct); // a pause may be extended while we sleep
            _next = DateTime.UtcNow + _gap;
            _gap = TimeSpan.FromTicks(Math.Max(options.Gap.Ticks, (long)(_gap.Ticks * GapRecovery)));
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>How long to stay quiet after a refusal: what the site asked for, else a doubling wait.</summary>
    public TimeSpan PauseFor(int attempt, TimeSpan? asked = null)
    {
        var backoff = TimeSpan.FromTicks(options.Backoff.Ticks << Math.Min(attempt, 10));
        var pause = asked is { } a && a > backoff ? a : backoff;
        return pause > MaxPause ? MaxPause : pause;
    }

    /// <summary>Nobody asks again for <paramref name="pause"/>, and the gap between requests widens.</summary>
    public async Task SlowDownAsync(TimeSpan pause)
    {
        await _gate.WaitAsync();
        try
        {
            var until = DateTime.UtcNow + pause;
            if (until > _next) _next = until;
            if (options.Gap > TimeSpan.Zero)
                _gap = TimeSpan.FromTicks(Math.Min(options.MaxGap.Ticks, (long)(Math.Max(_gap.Ticks, options.Gap.Ticks) * GapWidening)));
        }
        finally
        {
            _gate.Release();
        }
    }
}
