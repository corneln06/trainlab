namespace TrainLab.SharedKernel.Contracts.Imports;

/// <summary>Everything the import needs from one FIT file. Times are UTC.</summary>
public sealed record ParsedActivity(
    DateTimeOffset StartTime,
    IReadOnlyList<ParsedSession> Sessions,
    IReadOnlyList<ParsedRecord> Records);

/// <summary>One sport segment. A brick/multisport file has several.</summary>
public sealed record ParsedSession(
    string Sport,
    string? SubSport,
    DateTimeOffset StartTime,
    double ElapsedSeconds,
    double TimerSeconds,
    double? DistanceMeters,
    int? AverageHeartRate,
    int? MaxHeartRate);

/// <summary>One sample, usually one per second.</summary>
public sealed record ParsedRecord(
    DateTimeOffset Timestamp,
    int? HeartRate,
    double? SpeedMps,
    double? DistanceMeters,
    double? AltitudeMeters,
    int? Power,
    int? Cadence,
    double? Latitude,
    double? Longitude);