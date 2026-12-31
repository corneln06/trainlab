using Shouldly;

using TrainLab.Modules.Activities.Storing;

namespace TrainLab.UnitTests.Activities;

public class SameWorkoutTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 2, 7, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Starts_within_two_minutes_are_the_same_workout() =>
        SameWorkout.Matches(Start, 1800, Start.AddSeconds(90), 1700).ShouldBeTrue();

    [Fact]
    public void A_strava_leg_inside_a_multisport_file_is_the_same_workout()
    {
        // FIT multisport: 3 hours. Strava's bike leg starts 40 minutes in and lasts 90 minutes.
        SameWorkout.Matches(Start, 3 * 3600, Start.AddMinutes(40), 90 * 60).ShouldBeTrue();
    }

    [Fact]
    public void Back_to_back_workouts_are_different()
    {
        // Warm-up run 20 min, then a separate 60 min run starting right after.
        SameWorkout.Matches(Start, 20 * 60, Start.AddMinutes(21), 60 * 60).ShouldBeFalse();
    }

    [Fact]
    public void Workouts_on_different_days_are_different() =>
        SameWorkout.Matches(Start, 3600, Start.AddDays(1), 3600).ShouldBeFalse();
}
