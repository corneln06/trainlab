namespace TrainLab.SharedKernel.Contracts.Athletes;

/// <summary>
/// The Profile module's public read API. Analytics asks through this interface
/// instead of querying Profile's tables, so the module boundary stays intact.
/// </summary>
public interface IAthleteMetricsProvider
{
    /// <param name="sport">FIT sport name, e.g. "Running" or "Cycling".</param>
    /// <param name="date">The day of the activity: picks the zone set effective then.</param>
    Task<AthleteMetrics> GetAsync(Guid userId, string sport, DateOnly date, CancellationToken ct);

    /// <summary>The athlete's IANA time zone (e.g. "Europe/Copenhagen"), used to decide which day an activity counts for.</summary>
    Task<string> GetTimeZoneAsync(Guid userId, CancellationToken ct);
}

/// <summary>Everything needed to turn heart rate into training load. Any value may be missing.</summary>
public sealed record AthleteMetrics(
    int? RestingHr,
    int? MaxHr,
    int? Lthr,
    IReadOnlyList<ZoneBound> Zones);

/// <summary>One heart-rate zone; null bounds mean open-ended.</summary>
public sealed record ZoneBound(string Name, int? MinBpm, int? MaxBpm);
