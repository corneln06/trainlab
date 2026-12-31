using System.Security.Claims;

using FluentValidation;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Planning.Persistence;
using TrainLab.Modules.Planning.Steps;
using TrainLab.SharedKernel.Users;

namespace TrainLab.Modules.Planning.Workouts;

public static class PlanningEndpoints
{
    /// <summary>Longest range the calendar can ask for at once (a month view needs ~6 weeks).</summary>
    public const int MaxRangeDays = 120;

    public static IEndpointRouteBuilder MapPlanningEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/planning/workouts").WithTags("Planning");

        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapPost("/{id:guid}/status", SetStatusAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);

        return api;
    }

    private static async Task<Results<Ok<List<PlannedWorkoutDto>>, ValidationProblem>> ListAsync(
        DateOnly from, DateOnly to, ClaimsPrincipal user, PlanningDbContext db, AthleteDays days,
        CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber > MaxRangeDays)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["to"] = [$"'to' must be on or after 'from' and at most {MaxRangeDays} days later."],
            });

        var userId = user.GetUserId();
        var today = await days.TodayAsync(userId, ct);
        var workouts = await db.PlannedWorkouts.AsNoTracking()
            .Where(w => w.UserId == userId && w.Date >= from && w.Date <= to)
            .OrderBy(w => w.Date).ThenBy(w => w.CreatedAt)
            .ToListAsync(ct);

        return TypedResults.Ok(workouts.Select(w => PlannedWorkoutDto.From(w, today)).ToList());
    }

    private static async Task<Results<Ok<PlannedWorkoutDto>, NotFound>> GetAsync(
        Guid id, ClaimsPrincipal user, PlanningDbContext db, AthleteDays days, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var workout = await db.PlannedWorkouts.AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == id && w.UserId == userId, ct);
        return workout is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(PlannedWorkoutDto.From(workout, await days.TodayAsync(userId, ct)));
    }

    private static async Task<Results<Created<PlannedWorkoutDto>, ValidationProblem>> CreateAsync(
        PlannedWorkoutRequest request, IValidator<PlannedWorkoutRequest> validator, ClaimsPrincipal user,
        PlanningDbContext db, AthleteDays days, TimeProvider clock, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return TypedResults.ValidationProblem(validation.ToDictionary());

        var userId = user.GetUserId();
        var now = clock.GetUtcNow();
        var workout = new PlannedWorkout
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Sport = request.Sport,
            Title = request.Title,
            CreatedAt = now,
        };
        Apply(workout, request, now);
        db.PlannedWorkouts.Add(workout);
        await db.SaveChangesAsync(ct);

        var dto = PlannedWorkoutDto.From(workout, await days.TodayAsync(userId, ct));
        return TypedResults.Created($"/api/planning/workouts/{workout.Id}", dto);
    }

    private static async Task<Results<Ok<PlannedWorkoutDto>, NotFound, ValidationProblem>> UpdateAsync(
        Guid id, PlannedWorkoutRequest request, IValidator<PlannedWorkoutRequest> validator, ClaimsPrincipal user,
        PlanningDbContext db, AthleteDays days, TimeProvider clock, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return TypedResults.ValidationProblem(validation.ToDictionary());

        var userId = user.GetUserId();
        var workout = await db.PlannedWorkouts.SingleOrDefaultAsync(w => w.Id == id && w.UserId == userId, ct);
        if (workout is null)
            return TypedResults.NotFound();

        Apply(workout, request, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(PlannedWorkoutDto.From(workout, await days.TodayAsync(userId, ct)));
    }

    /// <summary>Skip a workout, or undo a skip. Completion is set by a matching activity, never by hand.</summary>
    private static async Task<Results<Ok<PlannedWorkoutDto>, NotFound, ValidationProblem>> SetStatusAsync(
        Guid id, WorkoutStatusRequest request, ClaimsPrincipal user, PlanningDbContext db, AthleteDays days,
        TimeProvider clock, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var workout = await db.PlannedWorkouts.SingleOrDefaultAsync(w => w.Id == id && w.UserId == userId, ct);
        if (workout is null)
            return TypedResults.NotFound();

        if (request.Status == WorkoutStatus.Completed || workout.Status == WorkoutStatus.Completed)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = ["A workout is completed by its activity; that can't be set or undone by hand."],
            });

        workout.Status = request.Status;
        workout.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(PlannedWorkoutDto.From(workout, await days.TodayAsync(userId, ct)));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteAsync(
        Guid id, ClaimsPrincipal user, PlanningDbContext db, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var deleted = await db.PlannedWorkouts
            .Where(w => w.Id == id && w.UserId == userId)
            .ExecuteDeleteAsync(ct);
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static void Apply(PlannedWorkout workout, PlannedWorkoutRequest request, DateTimeOffset now)
    {
        var steps = request.Steps ?? [];
        workout.Date = request.Date;
        workout.Sport = request.Sport;
        workout.Title = request.Title.Trim();
        workout.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        workout.Intensity = request.Intensity;
        workout.StepsJson = StepJson.Serialize(steps);
        workout.PlannedSeconds = NullIfZero(StepCalculator.TotalSeconds(steps));
        workout.PlannedMeters = NullIfZero(StepCalculator.TotalMeters(steps));
        workout.UpdatedAt = now;
    }

    private static int? NullIfZero(int value) => value == 0 ? null : value;
}