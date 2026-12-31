using Shouldly;

using TrainLab.Modules.Planning.Completion;
using TrainLab.Modules.Planning.Steps;
using TrainLab.Modules.Planning.Workouts;

namespace TrainLab.UnitTests.Planning;

public class StepTests
{
    private static WorkoutStep Timed(StepKind kind, int seconds, TargetType type = TargetType.None, double? low = null, double? high = null) =>
        new(kind, new StepDuration(Seconds: seconds), type == TargetType.None ? null : new StepTarget(type, low, high));

    /// <summary>15 min warm-up, 6 x (4 min Z4 + 2 min Z1), 1 km cool-down.</summary>
    private static readonly IReadOnlyList<WorkoutStep> Intervals =
    [
        Timed(StepKind.WarmUp, 900, TargetType.HeartRateZone, 1, 2),
        new(StepKind.Repeat, Times: 6, Steps:
        [
            Timed(StepKind.Work, 240, TargetType.HeartRateZone, 4, 4),
            Timed(StepKind.Recovery, 120, TargetType.HeartRateZone, 1),
        ]),
        new(StepKind.CoolDown, new StepDuration(Meters: 1000)),
    ];

    [Fact]
    public void Totals_count_repeats_out()
    {
        StepCalculator.TotalSeconds(Intervals).ShouldBe(900 + 6 * 360);
        StepCalculator.TotalMeters(Intervals).ShouldBe(1000);
        StepCalculator.ExpandedCount(Intervals).ShouldBe(1 + 12 + 1);
    }

    [Fact]
    public void A_normal_interval_session_is_valid() =>
        StepRules.Validate(Intervals, PlannedSports.Running).ShouldBeEmpty();

    [Fact]
    public void Steps_survive_a_json_round_trip()
    {
        var json = StepJson.Serialize(Intervals);

        json.ShouldContain("\"HeartRateZone\"");
        StepJson.Serialize(StepJson.Deserialize(json)).ShouldBe(json);
        StepJson.Deserialize(json)[1].Steps!.Count.ShouldBe(2);
    }

    [Fact]
    public void A_step_needs_exactly_one_of_seconds_or_meters()
    {
        StepRules.Validate([new WorkoutStep(StepKind.Work)], PlannedSports.Running)
            .ShouldContain(e => e.Contains("set a duration"));
        StepRules.Validate([new WorkoutStep(StepKind.Work, new StepDuration(60, 200))], PlannedSports.Running)
            .ShouldContain(e => e.Contains("not both"));
    }

    [Fact]
    public void Repeats_cannot_be_nested_or_empty()
    {
        WorkoutStep inner = new(StepKind.Repeat, Times: 2, Steps: [Timed(StepKind.Work, 60)]);
        var errors = StepRules.Validate(
            [new WorkoutStep(StepKind.Repeat, Times: 3, Steps: [inner]), new WorkoutStep(StepKind.Repeat, Times: 2)],
            PlannedSports.Running);

        errors.ShouldContain(e => e.StartsWith("steps[0].steps[0]") && e.Contains("inside another repeat"));
        errors.ShouldContain(e => e.StartsWith("steps[1]") && e.Contains("at least one step"));
    }

    [Theory]
    [InlineData(TargetType.HeartRateZone, 8.0, null)]
    [InlineData(TargetType.HeartRateZone, 2.5, null)]
    [InlineData(TargetType.HeartRate, 150.0, 140.0)]
    [InlineData(TargetType.Rpe, 11.0, null)]
    public void Impossible_targets_are_rejected(TargetType type, double low, double? high) =>
        StepRules.Validate([Timed(StepKind.Work, 300, type, low, high)], PlannedSports.Running).ShouldNotBeEmpty();

    [Fact]
    public void Too_many_steps_after_counting_out_repeats_is_rejected() =>
        StepRules.Validate(
                [new WorkoutStep(StepKind.Repeat, Times: 30, Steps: [Timed(StepKind.Work, 30), Timed(StepKind.Recovery, 30)])],
                PlannedSports.Running)
            .ShouldContain(e => e.Contains("at most 50 steps"));

    [Fact]
    public void Only_multisport_steps_have_their_own_sport()
    {
        IReadOnlyList<WorkoutStep> brick =
        [
            new(StepKind.Work, new StepDuration(Seconds: 3600), Sport: PlannedSports.Cycling),
            new(StepKind.Rest, new StepDuration(Seconds: 120)),
            new(StepKind.Work, new StepDuration(Seconds: 1200), Sport: PlannedSports.Running),
        ];

        StepRules.Validate(brick, PlannedSports.Multisport).ShouldBeEmpty();
        StepRules.Validate(brick, PlannedSports.Running).ShouldContain(e => e.Contains("only steps of a multisport"));
    }

    [Fact]
    public void Matching_prefers_the_same_sport_then_multisport()
    {
        static PlannedWorkout Plan(string sport) => new() { Sport = sport, Title = sport };
        var bike = Plan(PlannedSports.Cycling);
        var brick = Plan(PlannedSports.Multisport);

        PlanMatching.Pick([brick, bike], "Cycling").ShouldBe(bike);
        PlanMatching.Pick([brick, bike], "Running").ShouldBe(brick);
        PlanMatching.Pick([bike], "Swimming").ShouldBeNull();
    }
}