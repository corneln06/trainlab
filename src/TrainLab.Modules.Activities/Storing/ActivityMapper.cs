using TrainLab.Modules.Activities.Activities;
using TrainLab.SharedKernel.Contracts.Imports;

namespace TrainLab.Modules.Activities.Storing;

/// <summary>Turns a parsed workout (FIT file or Strava) into an activity and its samples. Pure, so it is unit-tested.</summary>
public static class ActivityMapper
{
    public const string MultisportName = "Multisport";

    public static Activity ToActivity(
        ParsedActivity parsed, Guid userId, ActivitySource source, DateTimeOffset now)
    {
        var sessions = parsed.Sessions;
        var single = sessions.Count == 1 ? sessions[0] : null;

        return new Activity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = source.Kind,
            RawFileId = source.RawFileId,
            ExternalId = source.ExternalId,
            Sport = single?.Sport ?? MultisportName,
            SubSport = single?.SubSport,
            StartedAt = parsed.StartTime,
            ElapsedSeconds = sessions.Sum(s => s.ElapsedSeconds),
            TimerSeconds = sessions.Sum(s => s.TimerSeconds),
            DistanceMeters = SumOrNull(sessions.Select(s => s.DistanceMeters)),
            AverageHeartRate = TimeWeightedAverageHeartRate(sessions),
            MaxHeartRate = sessions.Max(s => s.MaxHeartRate),
            CreatedAt = now,
        };
    }

    /// <summary>
    /// One sample per timestamp. Some devices write two records with the same second;
    /// the (activity_id, time) key would reject that, so the last one wins.
    /// </summary>
    public static List<ActivitySample> ToSamples(ParsedActivity parsed, Guid activityId) =>
        parsed.Records
            .GroupBy(r => r.Timestamp)
            .Select(g => g.Last())
            .OrderBy(r => r.Timestamp)
            .Select(r => new ActivitySample
            {
                ActivityId = activityId,
                Time = r.Timestamp,
                HeartRate = r.HeartRate,
                SpeedMps = r.SpeedMps,
                DistanceMeters = r.DistanceMeters,
                AltitudeMeters = r.AltitudeMeters,
                Power = r.Power,
                Cadence = r.Cadence,
                Latitude = r.Latitude,
                Longitude = r.Longitude,
            })
            .ToList();

    private static double? SumOrNull(IEnumerable<double?> values)
    {
        var present = values.Where(v => v.HasValue).Select(v => v!.Value).ToList();
        return present.Count == 0 ? null : present.Sum();
    }

    private static int? TimeWeightedAverageHeartRate(IReadOnlyList<ParsedSession> sessions)
    {
        var withHr = sessions.Where(s => s.AverageHeartRate.HasValue && s.TimerSeconds > 0).ToList();
        if (withHr.Count == 0)
            return null;

        var weighted = withHr.Sum(s => s.AverageHeartRate!.Value * s.TimerSeconds);
        return (int)Math.Round(weighted / withHr.Sum(s => s.TimerSeconds), MidpointRounding.AwayFromZero);
    }
}