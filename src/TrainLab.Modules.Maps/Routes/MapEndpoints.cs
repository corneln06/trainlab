using System.Security.Claims;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Maps.Persistence;
using TrainLab.SharedKernel.Users;

namespace TrainLab.Modules.Maps.Routes;

public record HeatCellDto(double Lat, double Lon, int Count);

public record HeatmapDto(int Activities, IReadOnlyList<HeatCellDto> Cells);

public static class MapEndpoints
{
    public static IEndpointRouteBuilder MapMapEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/maps").WithTags("Maps");
        group.MapGet("/heatmap", GetHeatmapAsync);
        return api;
    }

    private static async Task<Ok<HeatmapDto>> GetHeatmapAsync(
        ClaimsPrincipal user, MapsDbContext db, CancellationToken ct, string? sport = null)
    {
        var userId = user.GetUserId();
        var query = db.ActivityRoutes.AsNoTracking().Where(r => r.UserId == userId);
        if (!string.IsNullOrWhiteSpace(sport))
            query = query.Where(r => r.Sport == sport);

        var routes = await query.Select(r => r.Path).ToListAsync(ct);

        var cells = HeatmapGrid.Build(routes.SelectMany(path =>
                path.Coordinates.Select(c => new GeoPoint(c.Y, c.X))))
            .Select(c => new HeatCellDto(c.Latitude, c.Longitude, c.Count))
            .ToList();

        return TypedResults.Ok(new HeatmapDto(routes.Count, cells));
    }
}
