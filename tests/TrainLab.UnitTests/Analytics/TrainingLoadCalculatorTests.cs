using Shouldly;

using TrainLab.Modules.Analytics.Calculations;

namespace TrainLab.UnitTests.Analytics;

public class TrainingLoadCalculatorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);

    /// <summary>One sample per second at a constant heart rate.</summary>
    private static List<HrSample> Steady(int hr, int seconds) =>
        Enumerable.Range(0, seconds + 1).Select(i => new HrSample(Start.AddSeconds(i), hr, 3.0)).ToList();

    [Fact]
    public void One_hour_at_threshold_is_100()
    {
        var result = TrainingLoadCalculator.Calculate(Steady(170, 3600), restingHr: 50, maxHr: 195, lthr: 170);

        result.ShouldNotBeNull();
        result.Value.Method.ShouldBe(LoadMethod.NormalizedTrimp);
        result.Value.Load.ShouldBe(100, tolerance: 0.01);
    }

    [Fact]
    public void Half_an_hour_at_threshold_is_50()
    {
        var result = TrainingLoadCalculator.Calculate(Steady(170, 1800), 50, 195, 170);

        result!.Value.Load.ShouldBe(50, tolerance: 0.01);
    }

    [Fact]
    public void Easy_hour_counts_far_less_than_a_threshold_hour()
    {
        var easy = TrainingLoadCalculator.Calculate(Steady(130, 3600), 50, 195, 170)!.Value.Load;

        easy.ShouldBeLessThan(60);
        easy.ShouldBeGreaterThan(20);
    }

    [Fact]
    public void Without_resting_and_max_hr_it_falls_back_to_hrtss()
    {
        var result = TrainingLoadCalculator.Calculate(Steady(170, 3600), null, null, 170);

        result!.Value.Method.ShouldBe(LoadMethod.HrTss);
        result.Value.Load.ShouldBe(100, tolerance: 0.01);
    }

    [Fact]
    public void Without_lthr_there_is_no_load()
    {
        TrainingLoadCalculator.Calculate(Steady(170, 3600), 50, 195, null).ShouldBeNull();
    }

    [Fact]
    public void Long_gaps_count_only_ten_seconds()
    {
        // Two samples 10 minutes apart (auto-pause): only 10 s may count, not 600 s.
        List<HrSample> samples = [new(Start, 170, 3.0), new(Start.AddMinutes(10), 170, 3.0)];

        var load = TrainingLoadCalculator.Calculate(samples, 50, 195, 170)!.Value.Load;

        load.ShouldBe(100 * 10 / 3600.0, tolerance: 0.001);
    }
}
