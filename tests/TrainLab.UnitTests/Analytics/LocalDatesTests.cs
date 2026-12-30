using Shouldly;

using TrainLab.Modules.Analytics.Calculations;

namespace TrainLab.UnitTests.Analytics;

public class LocalDatesTests
{
    [Fact]
    public void Just_after_midnight_in_copenhagen_counts_for_the_local_day()
    {
        // 23:30 UTC on 1 Dec = 00:30 on 2 Dec in Copenhagen (UTC+1 in winter).
        var moment = new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);

        LocalDates.ToLocalDate(moment, "Europe/Copenhagen").ShouldBe(new DateOnly(2026, 12, 2));
        LocalDates.ToLocalDate(moment, "UTC").ShouldBe(new DateOnly(2026, 12, 1));
    }

    [Fact]
    public void Summer_time_is_respected()
    {
        // 22:30 UTC on 1 Jul = 00:30 on 2 Jul in Copenhagen (UTC+2 in summer).
        var moment = new DateTimeOffset(2026, 7, 1, 22, 30, 0, TimeSpan.Zero);

        LocalDates.ToLocalDate(moment, "Europe/Copenhagen").ShouldBe(new DateOnly(2026, 7, 2));
    }

    [Fact]
    public void Unknown_time_zone_falls_back_to_utc()
    {
        var moment = new DateTimeOffset(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);

        LocalDates.ToLocalDate(moment, "Mars/Olympus_Mons").ShouldBe(new DateOnly(2026, 12, 1));
    }
}
