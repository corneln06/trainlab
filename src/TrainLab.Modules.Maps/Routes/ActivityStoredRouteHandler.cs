using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using NetTopologySuite.Geometries;

using TrainLab.Modules.Maps.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Maps.Routes;

/// <summary>Keeps a privacy-trimmed copy of each GPS track for the heatmap.</summary>
public sealed class ActivityStoredRouteHandler(
    MapsDbContext db,
    ILogger<ActivityStoredRouteHandler> logger) : IEventHandler<ActivityStored>
{
    private static readonly GeometryFactory Factory = new(new PrecisionModel(), 4326);

    public async Task HandleAsync(ActivityStored e, CancellationToken cancellationToken)
    {
        var points = e.Samples
            .Where(s => s.Latitude is not null && s.Longitude is not null)
            .Select(s => new GeoPoint(s.Latitude!.Value, s.Longitude!.Value))
            .ToList();

        var trimmed = RoutePrivacy.Trim(points);
        if (trimmed.Count < 2)
            return; // treadmill, pool, or too short once trimmed

        if (await db.ActivityRoutes.AnyAsync(r => r.ActivityId == e.ActivityId, cancellationToken))
            return;

        var line = Factory.CreateLineString(
            trimmed.Select(p => new Coordinate(p.Longitude, p.Latitude)).ToArray());

        db.ActivityRoutes.Add(new ActivityRoute
        {
            ActivityId = e.ActivityId,
            UserId = e.UserId,
            Sport = e.Sport,
            StartedAt = e.StartedAt,
            Path = line,
        });
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Stored route for activity {ActivityId}: {Points} points", e.ActivityId, trimmed.Count);
    }
}
