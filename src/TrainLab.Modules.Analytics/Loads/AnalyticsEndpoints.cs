using System.Security.Claims;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Analytics.Calculations;
using TrainLab.Modules.Analytics.Persistence;
using TrainLab.Modules.Analytics.Recalculation;
using TrainLab.SharedKernel.Contracts.Athletes;
using TrainLab.SharedKernel.Users;

namespace TrainLab.Modules.Analytics.Loads;

public static class AnalyticsEndpoints
{
    public const int MaxDays = 730;
    public const int MaxWeeks = 104;

    public static IEndpointRouteBuilder MapAnalyticsEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/analytics").WithTags("Analytics");

        group.MapGet("/activities/{activityId:guid}", GetActivityLoadAsync);
        group.MapGet("/pmc", GetPmcAsync);
        group.MapGet("/weekly", GetWeeklyAsync);
        group.MapPost("/recalculate", Recalculate);
        group.MapGet("/recalculate", GetRecalculationStatus);

        return api;
    }

    private static async Task<Results<Ok<ActivityLoadDto>, NotFound>> GetActivityLoadAsync(
        Guid activityId, ClaimsPrincipal user, AnalyticsDbContext db, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var load = await db.ActivityLoads.AsNoTracking()
            .SingleOrDefaultAsync(l => l.ActivityId == activityId && l.UserId == userId, ct);

        return load is null ? TypedResults.NotFound() : TypedResults.Ok(ActivityLoadDto.From(load));
    }

    private static async Task<Ok<List<PmcDayDto>>> GetPmcAsync(
        ClaimsPrincipal user, AnalyticsDbContext db, IAthleteMetricsProvider athletes, TimeProvider clock,
        CancellationToken ct, int days = 90)
    {
        days = Math.Clamp(days, 1, MaxDays);
        var userId = user.GetUserId();
        var today = LocalDates.ToLocalDate(clock.GetUtcNow(), await athletes.GetTimeZoneAsync(userId, ct));

        // All history is needed: CTL is a 42-day average that builds up from the first activity.
        var daily = await db.ActivityLoads.AsNoTracking()
            .Where(l => l.UserId == userId && l.Load != null && l.Date <= today)
            .GroupBy(l => l.Date)
            .Select(g => new { Date = g.Key, Load = g.Sum(l => l.Load!.Value) })
            .ToDictionaryAsync(x => x.Date, x => x.Load, ct);

        var pmc = PmcCalculator.Calculate(daily, today.AddDays(-(days - 1)), today);
        return TypedResults.Ok(pmc.Select(PmcDayDto.From).ToList());
    }

    private static async Task<Ok<List<WeekDto>>> GetWeeklyAsync(
        ClaimsPrincipal user, AnalyticsDbContext db, IAthleteMetricsProvider athletes, TimeProvider clock,
        CancellationToken ct, int weeks = 12)
    {
        weeks = Math.Clamp(weeks, 1, MaxWeeks);
        var userId = user.GetUserId();
        var today = LocalDates.ToLocalDate(clock.GetUtcNow(), await athletes.GetTimeZoneAsync(userId, ct));
        var thisWeek = WeekStart(today);
        var firstWeek = thisWeek.AddDays(-7 * (weeks - 1));

        var rows = await db.ActivityLoads.AsNoTracking()
            .Where(l => l.UserId == userId && l.Date >= firstWeek)
            .Select(l => new { l.Date, l.Load, l.MovingSeconds })
            .ToListAsync(ct);

        var byWeek = rows.ToLookup(r => WeekStart(r.Date));
        var result = Enumerable.Range(0, weeks)
            .Select(i => firstWeek.AddDays(7 * i))
            .Select(week => new WeekDto(
                week,
                Math.Round(byWeek[week].Sum(r => r.Load ?? 0), 1),
                byWeek[week].Sum(r => r.MovingSeconds),
                byWeek[week].Count()))
            .ToList();

        return TypedResults.Ok(result);
    }

    /// <summary>Queues a recalculation of all the user's activities (e.g. after importing before setting zones).</summary>
    private static Accepted<RecalculationStatusDto> Recalculate(ClaimsPrincipal user, RecalculationQueue queue)
    {
        var userId = user.GetUserId();
        queue.Enqueue(userId);
        return TypedResults.Accepted("/api/analytics/recalculate", new RecalculationStatusDto(true));
    }

    private static Ok<RecalculationStatusDto> GetRecalculationStatus(ClaimsPrincipal user, RecalculationQueue queue) =>
        TypedResults.Ok(new RecalculationStatusDto(queue.IsPending(user.GetUserId())));

    /// <summary>Monday of the date's week.</summary>
    public static DateOnly WeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
