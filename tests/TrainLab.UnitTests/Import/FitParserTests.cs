using Shouldly;

using TrainLab.Modules.Import.Parsing;

namespace TrainLab.UnitTests.Import;

public class FitParserTests
{
    private readonly FitParser _parser = new();

    private static FileStream Open(string fileName) =>
        File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestData", "fit", fileName));

    [Theory]
    [InlineData("outside_run.fit", "Running")]
    [InlineData("treadmill_run.fit", "Running")]
    [InlineData("long_run.fit", "Running")]
    [InlineData("intervals_run.fit", "Running")]
    [InlineData("runwithpause.fit", "Running")]
    [InlineData("outdoor-cycling.fit", "Cycling")]
    [InlineData("swimpool_training.fit", "Swimming")]
    public void Real_files_parse_with_the_right_sport(string fileName, string expectedSport)
    {
        using var stream = Open(fileName);

        var activity = _parser.Parse(stream);

        activity.Sessions.ShouldNotBeEmpty();
        activity.Sessions[0].Sport.ShouldBe(expectedSport);
        activity.Sessions[0].ElapsedSeconds.ShouldBeGreaterThan(0);
    }

    [Theory]
    [InlineData("outside_run.fit")]
    [InlineData("treadmill_run.fit")]
    [InlineData("outdoor-cycling.fit")]
    public void Records_are_in_time_order(string fileName)
    {
        using var stream = Open(fileName);

        var records = _parser.Parse(stream).Records;

        records.ShouldNotBeEmpty();
        records.Select(r => r.Timestamp).ShouldBeInOrder(SortDirection.Ascending);
    }

    [Fact]
    public void Outdoor_run_has_gps_positions()
    {
        using var stream = Open("outside_run.fit");

        var records = _parser.Parse(stream).Records;

        records.ShouldContain(r => r.Latitude != null && r.Longitude != null);
    }

    [Fact]
    public void Paused_run_has_more_elapsed_than_timer_time()
    {
        using var stream = Open("runwithpause.fit");

        var session = _parser.Parse(stream).Sessions[0];

        session.ElapsedSeconds.ShouldBeGreaterThan(session.TimerSeconds);
    }

    [Fact]
    public void Truncated_file_is_rejected()
    {
        using var stream = Open("corrupt-truncated.fit");

        Should.Throw<InvalidFitFileException>(() => _parser.Parse(stream));
    }

    [Fact]
    public void Non_fit_file_is_rejected()
    {
        using var stream = Open("not-a-fit.fit");

        Should.Throw<InvalidFitFileException>(() => _parser.Parse(stream));
    }
}