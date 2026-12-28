using TrainLab.Modules.Activities.Activities;

namespace TrainLab.Modules.Activities.Browsing;

public record ActivitySummaryDto(
    Guid Id,
    string Sport,
    string? SubSport,
    DateTimeOffset StartedAt,
    double ElapsedSeconds,
    double TimerSeconds,
    double? DistanceMeters,
    int? AverageHeartRate,
    int? MaxHeartRate,
    double? AverageSpeedMps)
{
    public static ActivitySummaryDto From(Activity a) => new(
        a.Id, a.Sport, a.SubSport, a.StartedAt, a.ElapsedSeconds, a.TimerSeconds,
        a.DistanceMeters, a.AverageHeartRate, a.MaxHeartRate,
        AverageSpeed(a.DistanceMeters, a.TimerSeconds));

    /// <summary>Moving speed: distance over timer time, so pauses don't drag it down.</summary>
    public static double? AverageSpeed(double? distanceMeters, double timerSeconds) =>
        distanceMeters is > 0 && timerSeconds > 0 ? distanceMeters / timerSeconds : null;
}

public record ActivityPageDto(
    IReadOnlyList<ActivitySummaryDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

/// <summary>One chart point. Offset is seconds since the activity started.</summary>
public record SamplePointDto(
    double OffsetSeconds,
    int? HeartRate,
    double? SpeedMps,
    double? DistanceMeters,
    double? AltitudeMeters,
    int? Power,
    int? Cadence);

public record ActivityDetailDto(
    ActivitySummaryDto Summary,
    int SampleCount,
    bool HasHeartRate,
    bool HasGps,
    bool HasPower);
