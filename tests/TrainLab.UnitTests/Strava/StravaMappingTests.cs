using System.Text.Json;

using Shouldly;

using TrainLab.Modules.Strava.Client;
using TrainLab.Modules.Strava.Sync;

namespace TrainLab.UnitTests.Strava;

public class StravaMappingTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 20, 8, 0, 0, TimeSpan.Zero);

    private static StravaActivitySummary Summary(string sportType = "Run", bool trainer = false) => new(
        Id: 42, Name: "Morning Run", SportType: sportType, Type: null, StartDate: Start,
        ElapsedTime: 1900, MovingTime: 1800, Distance: 5000, Manual: false, Trainer: trainer,
        HasHeartrate: true, AverageHeartrate: 151.6, MaxHeartrate: 172);

    private static StravaStreams Streams(string json) =>
        JsonSerializer.Deserialize<StravaStreams>(json, StravaClient.Json)!;

    [Fact]
    public void Streams_become_one_record_per_time_point()
    {
        var streams = Streams("""
        {
          "time": { "data": [0, 1, 2] },
          "heartrate": { "data": [120, 121, 122] },
          "velocity_smooth": { "data": [2.5, 2.6, 2.7] },
          "distance": { "data": [0, 2.6, 5.3] },
          "latlng": { "data": [[55.0, 4.0], [55.0001, 4.0001], [55.0002, 4.0002]] }
        }
        """);

        var parsed = StravaActivityMapper.ToParsedActivity(Summary(), streams);

        parsed.StartTime.ShouldBe(Start);
        parsed.Records.Count.ShouldBe(3);
        parsed.Records[2].Timestamp.ShouldBe(Start.AddSeconds(2));
        parsed.Records[2].HeartRate.ShouldBe(122);
        parsed.Records[2].SpeedMps.ShouldBe(2.7);
        parsed.Records[1].Latitude.ShouldBe(55.0001);
        parsed.Records[1].Longitude.ShouldBe(4.0001);
        parsed.Records[0].Power.ShouldBeNull();
    }

    [Fact]
    public void The_summary_becomes_one_session()
    {
        var session = StravaActivityMapper.ToParsedActivity(Summary(), Streams("{}")).Sessions.ShouldHaveSingleItem();

        session.Sport.ShouldBe("Running");
        session.ElapsedSeconds.ShouldBe(1900);
        session.TimerSeconds.ShouldBe(1800);
        session.DistanceMeters.ShouldBe(5000);
        session.AverageHeartRate.ShouldBe(152);
        session.MaxHeartRate.ShouldBe(172);
    }

    [Fact]
    public void An_activity_without_streams_still_maps() =>
        StravaActivityMapper.ToParsedActivity(Summary(), Streams("{}")).Records.ShouldBeEmpty();

    [Theory]
    [InlineData("Run", false, false, "Running", null)]
    [InlineData("Run", true, false, "Running", "Treadmill")]
    [InlineData("TrailRun", false, true, "Running", "Trail")]
    [InlineData("Ride", true, false, "Cycling", "IndoorCycling")]
    [InlineData("VirtualRide", false, false, "Cycling", "VirtualActivity")]
    [InlineData("Swim", false, false, "Swimming", "LapSwimming")]
    [InlineData("Swim", false, true, "Swimming", "OpenWater")]
    [InlineData("Kitesurf", false, true, "Generic", null)]
    public void Strava_sports_map_to_fit_names(string sportType, bool trainer, bool hasGps, string sport, string? subSport) =>
        StravaSports.Map(sportType, trainer, hasGps).ShouldBe((sport, subSport));
}
