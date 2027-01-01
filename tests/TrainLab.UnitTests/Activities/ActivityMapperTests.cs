using Shouldly;

using TrainLab.Modules.Activities.Storing;
using TrainLab.SharedKernel.Contracts.Imports;

namespace TrainLab.UnitTests.Activities;

public class ActivityMapperTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    private static ParsedSession Session(string sport, double timer, int? avgHr, int? maxHr, double? distance = 1000) =>
        new(sport, null, Start, timer + 10, timer, distance, avgHr, maxHr);

    private static ParsedRecord Record(int second, int? hr = 140) =>
        new(Start.AddSeconds(second), hr, 3.0, second * 3.0, 10, null, 85, null, null);

    [Fact]
    public void Single_session_keeps_its_sport_and_numbers()
    {
        var parsed = new ParsedActivity(Start, [Session("Running", 1800, 150, 172, 5000)], []);

        var activity = ActivityMapper.ToActivity(parsed, Guid.NewGuid(), ActivitySource.FitFile(Guid.NewGuid()), Now);

        activity.Sport.ShouldBe("Running");
        activity.StartedAt.ShouldBe(Start);
        activity.TimerSeconds.ShouldBe(1800);
        activity.ElapsedSeconds.ShouldBe(1810);
        activity.DistanceMeters.ShouldBe(5000);
        activity.AverageHeartRate.ShouldBe(150);
        activity.MaxHeartRate.ShouldBe(172);
        activity.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Several_sessions_become_one_multisport_activity()
    {
        // 30 min at 140 bpm, then 10 min at 160 bpm -> (140*1800 + 160*600) / 2400 = 145
        var parsed = new ParsedActivity(Start,
            [Session("Cycling", 1800, 140, 165, 15000), Session("Running", 600, 160, 178, 2000)], []);

        var activity = ActivityMapper.ToActivity(parsed, Guid.NewGuid(), ActivitySource.FitFile(Guid.NewGuid()), Now);

        activity.Sport.ShouldBe(ActivityMapper.MultisportName);
        activity.TimerSeconds.ShouldBe(2400);
        activity.DistanceMeters.ShouldBe(17000);
        activity.AverageHeartRate.ShouldBe(145);
        activity.MaxHeartRate.ShouldBe(178);
    }

    [Fact]
    public void Missing_heart_rate_and_distance_stay_null()
    {
        var parsed = new ParsedActivity(Start, [Session("Training", 600, null, null, null)], []);

        var activity = ActivityMapper.ToActivity(parsed, Guid.NewGuid(), ActivitySource.FitFile(Guid.NewGuid()), Now);

        activity.AverageHeartRate.ShouldBeNull();
        activity.MaxHeartRate.ShouldBeNull();
        activity.DistanceMeters.ShouldBeNull();
    }

    [Fact]
    public void Samples_with_the_same_timestamp_are_collapsed_and_sorted()
    {
        var parsed = new ParsedActivity(Start, [Session("Running", 3, 140, 150)],
            [Record(2), Record(0), Record(1, 130), Record(1, 131)]);

        var samples = ActivityMapper.ToSamples(parsed, Guid.NewGuid());

        samples.Count.ShouldBe(3);
        samples.Select(s => s.Time).ShouldBeInOrder(SortDirection.Ascending);
        samples[1].HeartRate.ShouldBe(131); // last record for that second wins
    }
}