namespace TrainLab.Modules.Activities.Storing;

/// <summary>
/// Decides whether two recordings are the same workout. Garmin syncs to Strava, so the
/// same run can arrive as a FIT file and as a Strava activity with slightly different
/// start times. A FIT multisport file also covers what Strava splits into swim/bike/run.
/// </summary>
public static class SameWorkout
{
    /// <summary>Starts this close together are the same workout.</summary>
    public static readonly TimeSpan StartTolerance = TimeSpan.FromMinutes(2);

    /// <summary>Or: they overlap for at least this share of the shorter one.</summary>
    public const double MinimumOverlap = 0.5;

    public static bool Matches(DateTimeOffset startA, double secondsA, DateTimeOffset startB, double secondsB)
    {
        if ((startA - startB).Duration() <= StartTolerance)
            return true;

        var endA = startA.AddSeconds(Math.Max(secondsA, 0));
        var endB = startB.AddSeconds(Math.Max(secondsB, 0));
        var overlap = (Min(endA, endB) - Max(startA, startB)).TotalSeconds;
        var shorter = Math.Min(secondsA, secondsB);

        return shorter > 0 && overlap >= MinimumOverlap * shorter;
    }

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
    private static DateTimeOffset Max(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
}
