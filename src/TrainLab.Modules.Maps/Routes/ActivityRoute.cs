using NetTopologySuite.Geometries;

namespace TrainLab.Modules.Maps.Routes;

/// <summary>
/// The privacy-trimmed GPS track of one activity, stored as a PostGIS LineString
/// (SRID 4326: x = longitude, y = latitude).
/// </summary>
public class ActivityRoute
{
    /// <summary>The Activities module's id. Plain key: no FK across modules.</summary>
    public Guid ActivityId { get; set; }
    public Guid UserId { get; set; }
    public required string Sport { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public required LineString Path { get; set; }
}
