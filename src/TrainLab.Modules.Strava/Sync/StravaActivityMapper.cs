using TrainLab.Modules.Strava.Client;
using TrainLab.SharedKernel.Contracts.Imports;

namespace TrainLab.Modules.Strava.Sync;

/// <summary>
/// Turns a Strava activity and its streams into the same ParsedActivity a FIT file produces,
/// so everything downstream (storage, load, maps) works unchanged. Pure, so it is unit-tested.
/// </summary>
public static class StravaActivityMapper
{
    public static ParsedActivity ToParsedActivity(StravaActivitySummary summary, StravaStreams streams)
    {
        var time = streams.Numbers("time");
        var heartRate = streams.Numbers("heartrate");
        var speed = streams.Numbers("velocity_smooth");
        var distance = streams.Numbers("distance");
        var altitude = streams.Numbers("altitude");
        var cadence = streams.Numbers("cadence");
        var watts = streams.Numbers("watts");
        var latLng = streams.LatLng();

        var records = new List<ParsedRecord>(time.Count);
        for (var i = 0; i < time.Count; i++)
        {
            if (time[i] is not { } offset)
                continue;

            var position = At(latLng, i);
            records.Add(new ParsedRecord(
                Timestamp: summary.StartDate.AddSeconds(offset),
                HeartRate: ToInt(At(heartRate, i)),
                SpeedMps: At(speed, i),
                DistanceMeters: At(distance, i),
                AltitudeMeters: At(altitude, i),
                Power: ToInt(At(watts, i)),
                Cadence: ToInt(At(cadence, i)),
                Latitude: position?.Item1,
                Longitude: position?.Item2));
        }

        var (sport, subSport) = StravaSports.Map(summary.Sport, summary.Trainer, latLng.Any(p => p is not null));
        var session = new ParsedSession(
            Sport: sport,
            SubSport: subSport,
            StartTime: summary.StartDate,
            ElapsedSeconds: summary.ElapsedTime,
            TimerSeconds: summary.MovingTime,
            DistanceMeters: summary.Distance > 0 ? summary.Distance : null,
            AverageHeartRate: ToInt(summary.AverageHeartrate),
            MaxHeartRate: ToInt(summary.MaxHeartrate));

        return new ParsedActivity(summary.StartDate, [session], records);
    }

    private static T? At<T>(IReadOnlyList<T?> values, int index) where T : struct =>
        index < values.Count ? values[index] : null;

    private static int? ToInt(double? value) =>
        value is { } v ? (int)Math.Round(v, MidpointRounding.AwayFromZero) : null;
}
