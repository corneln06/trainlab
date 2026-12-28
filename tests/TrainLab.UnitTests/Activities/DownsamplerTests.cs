using Shouldly;

using TrainLab.Modules.Activities.Browsing;

namespace TrainLab.UnitTests.Activities;

public class DownsamplerTests
{
    [Fact]
    public void Short_lists_are_returned_unchanged()
    {
        int[] items = [1, 2, 3];

        Downsampler.Take(items, 10).ShouldBe(items);
    }

    [Theory]
    [InlineData(10_000, 1000)]
    [InlineData(1001, 1000)]
    [InlineData(5, 2)]
    public void Long_lists_keep_first_last_and_the_requested_count(int count, int maxPoints)
    {
        var items = Enumerable.Range(0, count).ToList();

        var result = Downsampler.Take(items, maxPoints);

        result.Count.ShouldBe(maxPoints);
        result[0].ShouldBe(0);
        result[^1].ShouldBe(count - 1);
        result.ShouldBeInOrder(SortDirection.Ascending);
    }

    [Fact]
    public void Speed_is_moving_distance_over_timer_time()
    {
        ActivitySummaryDto.AverageSpeed(10_000, 2_500).ShouldBe(4.0);
        ActivitySummaryDto.AverageSpeed(null, 2_500).ShouldBeNull();
        ActivitySummaryDto.AverageSpeed(0, 2_500).ShouldBeNull();
        ActivitySummaryDto.AverageSpeed(1000, 0).ShouldBeNull();
    }
}
