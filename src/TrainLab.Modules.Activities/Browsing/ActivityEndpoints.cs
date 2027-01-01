using System.Security.Claims;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Activities.Persistence;
using TrainLab.SharedKernel.Users;

namespace TrainLab.Modules.Activities.Browsing;

public static class ActivityEndpoints
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int DefaultChartPoints = 1000;
    public const int MaxChartPoints = 5000;

    public static IEndpointRouteBuilder MapActivityEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/activities").WithTags("Activities");

        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapGet("/{id:guid}/samples", GetSamplesAsync);
        group.MapGet("/{id:guid}/route", GetRouteAsync);

        return api;
    }

    private static async Task<Ok<ActivityPageDto>> ListAsync(
        ClaimsPrincipal user, ActivitiesDbContext db, CancellationToken ct,
        int page = 1, int pageSize = DefaultPageSize, string? sport = null,
        DateTimeOffset? from = null, DateTimeOffset? to = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var userId = user.GetUserId();

        var query = db.Activities.AsNoTracking().Where(a => a.UserId == userId);
        if (!string.IsNullOrWhiteSpace(sport))
            query = query.Where(a => a.Sport == sport);
        // Optional time window, e.g. for the calendar: activities that started in [from, to).
        if (from is not null)
            query = query.Where(a => a.StartedAt >= from);
        if (to is not null)
            query = query.Where(a => a.StartedAt < to);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.StartedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return TypedResults.Ok(new ActivityPageDto(
            items.Select(ActivitySummaryDto.From).ToList(), page, pageSize, total));
    }

    private static async Task<Results<Ok<ActivityDetailDto>, NotFound>> GetAsync(
        Guid id, ClaimsPrincipal user, ActivitiesDbContext db, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var activity = await db.Activities.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);
        if (activity is null)
            return TypedResults.NotFound();

        var samples = db.ActivitySamples.Where(s => s.ActivityId == id);
        var detail = new ActivityDetailDto(
            ActivitySummaryDto.From(activity),
            SampleCount: await samples.CountAsync(ct),
            HasHeartRate: await samples.AnyAsync(s => s.HeartRate != null, ct),
            HasGps: await samples.AnyAsync(s => s.Latitude != null, ct),
            HasPower: await samples.AnyAsync(s => s.Power != null, ct));

        return TypedResults.Ok(detail);
    }

    private static async Task<Results<Ok<IReadOnlyList<SamplePointDto>>, NotFound>> GetSamplesAsync(
        Guid id, ClaimsPrincipal user, ActivitiesDbContext db, CancellationToken ct,
        int maxPoints = DefaultChartPoints)
    {
        var userId = user.GetUserId();
        var activity = await db.Activities.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct);
        if (activity is null)
            return TypedResults.NotFound();

        var samples = await db.ActivitySamples.AsNoTracking()
            .Where(s => s.ActivityId == id)
            .OrderBy(s => s.Time)
            .ToListAsync(ct);

        var points = Downsampler.Take(samples, Math.Clamp(maxPoints, 2, MaxChartPoints))
            .Select(s => new SamplePointDto(
                (s.Time - activity.StartedAt).TotalSeconds,
                s.HeartRate, s.SpeedMps, s.DistanceMeters, s.AltitudeMeters, s.Power, s.Cadence))
            .ToList();

        return TypedResults.Ok<IReadOnlyList<SamplePointDto>>(points);
    }

    /// <summary>GPS track as [lat, lon] pairs, for the activity's own map.</summary>
    private static async Task<Results<Ok<IReadOnlyList<double[]>>, NotFound>> GetRouteAsync(
        Guid id, ClaimsPrincipal user, ActivitiesDbContext db, CancellationToken ct,
        int maxPoints = DefaultChartPoints)
    {
        var userId = user.GetUserId();
        var owns = await db.Activities.AnyAsync(a => a.Id == id && a.UserId == userId, ct);
        if (!owns)
            return TypedResults.NotFound();

        var positions = await db.ActivitySamples.AsNoTracking()
            .Where(s => s.ActivityId == id && s.Latitude != null && s.Longitude != null)
            .OrderBy(s => s.Time)
            .Select(s => new { Lat = s.Latitude!.Value, Lon = s.Longitude!.Value })
            .ToListAsync(ct);

        var route = Downsampler.Take(positions, Math.Clamp(maxPoints, 2, MaxChartPoints))
            .Select(p => new[] { p.Lat, p.Lon })
            .ToList();

        return TypedResults.Ok<IReadOnlyList<double[]>>(route);
    }
}