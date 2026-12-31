using System.Globalization;
using System.Net.Http.Headers;

namespace TrainLab.Modules.Strava.Client;

/// <summary>
/// Strava limits every app (not every user) per 15 minutes and per day, and reports usage in
/// response headers. This keeps the latest numbers so the sync can slow down before hitting the
/// limit, leaving room for the user's own clicks. One instance for the whole app.
/// </summary>
public sealed class StravaRateLimit(TimeProvider clock)
{
    /// <summary>Requests kept free in each window for interactive use.</summary>
    public const int Reserve = 5;

    private readonly Lock _lock = new();
    private Window _current = new(100, 1000, 0, 0, DateTimeOffset.MinValue);

    public Window Current
    {
        get { lock (_lock) return _current; }
    }

    /// <summary>Reads X-ReadRateLimit-* (falling back to X-RateLimit-*) from a response.</summary>
    public void Update(HttpResponseHeaders headers)
    {
        var limit = Pair(headers, "X-ReadRateLimit-Limit") ?? Pair(headers, "X-RateLimit-Limit");
        var usage = Pair(headers, "X-ReadRateLimit-Usage") ?? Pair(headers, "X-RateLimit-Usage");
        if (limit is null || usage is null)
            return;

        lock (_lock)
            _current = new Window(limit.Value.A, limit.Value.B, usage.Value.A, usage.Value.B, clock.GetUtcNow());
    }

    /// <summary>
    /// How long to wait before the next background request: zero if there is room, until the next
    /// quarter hour if the 15-minute window is (nearly) used up, null if today's limit is.
    /// </summary>
    public TimeSpan? WaitBeforeNextRequest()
    {
        var now = clock.GetUtcNow();
        var w = Current;

        // The numbers are from an earlier window: Strava resets at :00, :15, :30, :45 and at midnight UTC.
        var sameQuarter = QuarterStart(w.ObservedAt) == QuarterStart(now);
        var sameDay = w.ObservedAt.UtcDateTime.Date == now.UtcDateTime.Date;

        if (sameDay && w.LimitDaily > 0 && w.UsedDaily >= w.LimitDaily - Reserve)
            return null;
        if (sameQuarter && w.Limit15Min > 0 && w.Used15Min >= w.Limit15Min - Reserve)
            return QuarterStart(now).AddMinutes(15) - now + TimeSpan.FromSeconds(5);
        return TimeSpan.Zero;
    }

    public static DateTimeOffset QuarterStart(DateTimeOffset t)
    {
        var utc = t.ToUniversalTime();
        return new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute / 15 * 15, 0, TimeSpan.Zero);
    }

    public static (int A, int B)? ParsePair(string? value)
    {
        var parts = value?.Split(',');
        if (parts is not { Length: 2 }
            || !int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var a)
            || !int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var b))
            return null;
        return (a, b);
    }

    private static (int A, int B)? Pair(HttpResponseHeaders headers, string name) =>
        headers.TryGetValues(name, out var values) ? ParsePair(values.FirstOrDefault()) : null;

    public sealed record Window(int Limit15Min, int LimitDaily, int Used15Min, int UsedDaily, DateTimeOffset ObservedAt);
}
