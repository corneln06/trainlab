using Shouldly;

using TrainLab.Modules.Maps.Routes;

namespace TrainLab.UnitTests.Maps;

public class RoutePrivacyTests
{
    // ~111 m per 0.001° of latitude.
    private static List<GeoPoint> NorthwardLine(int points, double stepDegrees = 0.0002) =>
        Enumerable.Range(0, points).Select(i => new GeoPoint(55.0 + i * stepDegrees, 10.0)).ToList();

    [Fact]
    public void Haversine_matches_a_known_distance()
    {
        // 0.01° of latitude ≈ 1112 m.
        RoutePrivacy.Distance(new GeoPoint(55.0, 10.0), new GeoPoint(55.01, 10.0)).ShouldBe(1112, tolerance: 2);
    }

    [Fact]
    public void Nothing_near_start_or_end_is_kept()
    {
        var route = NorthwardLine(100); // ~2.2 km
        var start = route[0];
        var end = route[^1];

        var kept = RoutePrivacy.Trim(route);

        kept.ShouldNotBeEmpty();
        kept.ShouldAllBe(p => RoutePrivacy.Distance(p, start) >= RoutePrivacy.TrimMeters
                           && RoutePrivacy.Distance(p, end) >= RoutePrivacy.TrimMeters);
    }

    [Fact]
    public void A_short_loop_around_home_disappears_completely()
    {
        RoutePrivacy.Trim(NorthwardLine(10)).ShouldBeEmpty(); // ~200 m
    }

    [Fact]
    public void Points_closer_than_the_spacing_are_thinned()
    {
        var dense = NorthwardLine(1000, stepDegrees: 0.00003); // ~3.3 m apart

        var kept = RoutePrivacy.Trim(dense);

        for (var i = 1; i < kept.Count; i++)
            RoutePrivacy.Distance(kept[i - 1], kept[i]).ShouldBeGreaterThanOrEqualTo(RoutePrivacy.MinSpacingMeters);
    }

    [Fact]
    public void Heatmap_counts_points_per_cell()
    {
        GeoPoint[] points = [new(55.00001, 10.00001), new(55.00002, 10.00002), new(55.01, 10.01)];

        var cells = HeatmapGrid.Build(points);

        cells.Count.ShouldBe(2);
        cells[0].Count.ShouldBe(2);
    }
}
