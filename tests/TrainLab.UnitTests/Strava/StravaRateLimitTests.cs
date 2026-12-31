using Shouldly;

using TrainLab.Modules.Strava.Client;

namespace TrainLab.UnitTests.Strava;

public class StravaRateLimitTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static HttpResponseMessage Response(string limit, string usage)
    {
        var response = new HttpResponseMessage();
        response.Headers.Add("X-ReadRateLimit-Limit", limit);
        response.Headers.Add("X-ReadRateLimit-Usage", usage);
        return response;
    }

    [Theory]
    [InlineData("100,1000", 100, 1000)]
    [InlineData(" 7 , 42 ", 7, 42)]
    public void Header_pairs_are_parsed(string value, int a, int b) =>
        StravaRateLimit.ParsePair(value).ShouldBe((a, b));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("100")]
    [InlineData("a,b")]
    public void Bad_header_values_are_ignored(string? value) =>
        StravaRateLimit.ParsePair(value).ShouldBeNull();

    [Fact]
    public void With_room_left_there_is_no_wait()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 20, 10, 7, 0, TimeSpan.Zero));
        var limit = new StravaRateLimit(clock);
        limit.Update(Response("100,1000", "20,300").Headers);

        limit.WaitBeforeNextRequest().ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void A_full_quarter_hour_waits_until_the_next_one()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 20, 10, 7, 0, TimeSpan.Zero));
        var limit = new StravaRateLimit(clock);
        limit.Update(Response("100,1000", "97,300").Headers);

        // Resets at 10:15; 8 minutes plus a few seconds of margin.
        limit.WaitBeforeNextRequest()!.Value.TotalMinutes.ShouldBeInRange(8, 8.2);

        clock.Now = new DateTimeOffset(2026, 12, 20, 10, 15, 1, TimeSpan.Zero);
        limit.WaitBeforeNextRequest().ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void A_used_up_day_stops_until_midnight_utc()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 20, 22, 0, 0, TimeSpan.Zero));
        var limit = new StravaRateLimit(clock);
        limit.Update(Response("100,1000", "10,998").Headers);

        limit.WaitBeforeNextRequest().ShouldBeNull();

        clock.Now = new DateTimeOffset(2026, 12, 21, 0, 0, 30, TimeSpan.Zero);
        limit.WaitBeforeNextRequest().ShouldBe(TimeSpan.Zero);
    }
}
