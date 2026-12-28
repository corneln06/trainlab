using Shouldly;

using TrainLab.Modules.Analytics.Calculations;
using TrainLab.Modules.Analytics.Loads;

namespace TrainLab.UnitTests.Analytics;

public class PmcCalculatorTests
{
    private static readonly DateOnly Day1 = new(2026, 12, 1);

    [Fact]
    public void First_day_moves_ctl_and_atl_by_their_time_constants()
    {
        var pmc = PmcCalculator.Calculate(new Dictionary<DateOnly, double> { [Day1] = 100 }, Day1, Day1);

        var day = pmc.ShouldHaveSingleItem();
        day.Ctl.ShouldBe(100.0 / 42, tolerance: 1e-9);
        day.Atl.ShouldBe(100.0 / 7, tolerance: 1e-9);
        day.Tsb.ShouldBe(0); // form is from yesterday: nothing yet
    }

    [Fact]
    public void Form_uses_yesterdays_fitness_and_fatigue()
    {
        var pmc = PmcCalculator.Calculate(new Dictionary<DateOnly, double> { [Day1] = 100 }, Day1, Day1.AddDays(1));

        pmc[1].Load.ShouldBe(0);
        pmc[1].Tsb.ShouldBe(pmc[0].Ctl - pmc[0].Atl, tolerance: 1e-9);
    }

    [Fact]
    public void Constant_daily_load_converges_to_that_load()
    {
        var loads = Enumerable.Range(0, 400).ToDictionary(i => Day1.AddDays(i), _ => 50.0);

        var last = PmcCalculator.Calculate(loads, Day1.AddDays(399), Day1.AddDays(399)).Single();

        last.Ctl.ShouldBe(50, tolerance: 0.01);
        last.Atl.ShouldBe(50, tolerance: 0.01);
    }

    [Fact]
    public void History_before_the_window_still_counts()
    {
        var loads = new Dictionary<DateOnly, double> { [Day1] = 100 };

        var window = PmcCalculator.Calculate(loads, Day1.AddDays(10), Day1.AddDays(10)).Single();

        window.Ctl.ShouldBeGreaterThan(0);
    }

    [Theory]
    [InlineData("2026-12-28", "2026-12-28")] // Monday
    [InlineData("2026-12-31", "2026-12-28")] // Thursday
    [InlineData("2027-01-03", "2026-12-28")] // Sunday
    public void Weeks_start_on_monday(string date, string monday)
    {
        AnalyticsEndpoints.WeekStart(DateOnly.Parse(date)).ShouldBe(DateOnly.Parse(monday));
    }
}
