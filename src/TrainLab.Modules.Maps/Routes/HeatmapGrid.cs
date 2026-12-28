namespace TrainLab.Modules.Maps.Routes;

/// <summary>One heatmap cell: its centre and how many route points fell into it.</summary>
public readonly record struct HeatCell(double Latitude, double Longitude, int Count);

/// <summary>
/// Bins route points into a grid of roughly <c>cellSizeDegrees</c> (0.0005° ≈ 55 m north-south).
/// Sending a few thousand weighted cells is much lighter for the browser than every GPS point.
/// </summary>
public static class HeatmapGrid
{
    public const double DefaultCellSizeDegrees = 0.0005;

    public static IReadOnlyList<HeatCell> Build(IEnumerable<GeoPoint> points, double cellSizeDegrees = DefaultCellSizeDegrees)
    {
        return points
            .GroupBy(p => (Lat: (long)Math.Floor(p.Latitude / cellSizeDegrees),
                           Lon: (long)Math.Floor(p.Longitude / cellSizeDegrees)))
            .Select(g => new HeatCell(
                (g.Key.Lat + 0.5) * cellSizeDegrees,
                (g.Key.Lon + 0.5) * cellSizeDegrees,
                g.Count()))
            .OrderByDescending(c => c.Count)
            .ToList();
    }
}
