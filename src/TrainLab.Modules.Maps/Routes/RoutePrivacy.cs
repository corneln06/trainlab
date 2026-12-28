namespace TrainLab.Modules.Maps.Routes;

public readonly record struct GeoPoint(double Latitude, double Longitude);

/// <summary>
/// Most runs start and end at home. Before a route is stored for the heatmap,
/// everything within <see cref="TrimMeters"/> of the start and of the end is cut off,
/// and the remaining points are thinned so neighbours are at least <see cref="MinSpacingMeters"/> apart.
/// </summary>
public static class RoutePrivacy
{
    public const double TrimMeters = 300;
    public const double MinSpacingMeters = 15;
    private const double EarthRadiusMeters = 6_371_000;

    public static IReadOnlyList<GeoPoint> Trim(IReadOnlyList<GeoPoint> points)
    {
        if (points.Count < 2)
            return [];

        var start = points[0];
        var end = points[^1];

        var kept = new List<GeoPoint>();
        foreach (var p in points)
        {
            if (Distance(p, start) < TrimMeters || Distance(p, end) < TrimMeters)
                continue;
            if (kept.Count > 0 && Distance(kept[^1], p) < MinSpacingMeters)
                continue;
            kept.Add(p);
        }
        return kept.Count >= 2 ? kept : [];
    }

    /// <summary>Great-circle distance (haversine) in meters.</summary>
    public static double Distance(GeoPoint a, GeoPoint b)
    {
        var dLat = ToRadians(b.Latitude - a.Latitude);
        var dLon = ToRadians(b.Longitude - a.Longitude);
        var h = Math.Pow(Math.Sin(dLat / 2), 2)
              + Math.Cos(ToRadians(a.Latitude)) * Math.Cos(ToRadians(b.Latitude)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * EarthRadiusMeters * Math.Asin(Math.Sqrt(h));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
