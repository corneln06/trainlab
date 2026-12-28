using Shouldly;

using TrainLab.Modules.Analytics.Calculations;
using TrainLab.SharedKernel.Contracts.Athletes;

namespace TrainLab.UnitTests.Analytics;

public class DecouplingAndZonesTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);

    private static List<HrSample> TwoHalves(int seconds, (int hr, double speed) first, (int hr, double speed) second) =>
        Enumerable.Range(0, seconds)
            .Select(i => i < seconds / 2
                ? new HrSample(Start.AddSeconds(i), first.hr, first.speed)
                : new HrSample(Start.AddSeconds(i), second.hr, second.speed))
            .ToList();

    [Fact]
    public void Same_pace_with_rising_heart_rate_is_positive_decoupling()
    {
        // EF1 = 3/150 = 0.02, EF2 = 3/160 = 0.01875 → 6.25 %
        var samples = TwoHalves(3600, (150, 3.0), (160, 3.0));

        DecouplingCalculator.Calculate(samples)!.Value.ShouldBe(6.25, tolerance: 0.001);
    }

    [Fact]
    public void Perfectly_steady_session_has_zero_decoupling()
    {
        DecouplingCalculator.Calculate(TwoHalves(3600, (150, 3.0), (150, 3.0)))!.Value.ShouldBe(0, tolerance: 0.001);
    }

    [Fact]
    public void Short_sessions_have_no_decoupling()
    {
        DecouplingCalculator.Calculate(TwoHalves(600, (150, 3.0), (160, 3.0))).ShouldBeNull();
    }

    private static readonly ZoneBound[] Zones =
    [
        new("Z1", null, 140),
        new("Z2", 141, 160),
        new("Z3", 161, null),
    ];

    [Theory]
    [InlineData(100, 0)]
    [InlineData(140, 0)]
    [InlineData(141, 1)]
    [InlineData(160, 1)]
    [InlineData(200, 2)]
    public void Heart_rate_falls_in_the_right_zone(int hr, int expectedZone)
    {
        ZoneTimeCalculator.IndexOf(hr, Zones).ShouldBe(expectedZone);
    }

    [Fact]
    public void Time_in_zones_adds_up()
    {
        var samples = TwoHalves(1201, (130, 3.0), (150, 3.0));

        var seconds = ZoneTimeCalculator.Calculate(samples, Zones);

        seconds.ShouldBe([600, 600, 0]);
    }
}
