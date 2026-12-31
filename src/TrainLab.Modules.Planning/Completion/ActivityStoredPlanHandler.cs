using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using TrainLab.Modules.Planning.Persistence;
using TrainLab.Modules.Planning.Workouts;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Planning.Completion;

/// <summary>
/// A stored activity completes the planned workout of that day (in the athlete's time zone) with
/// the same sport. A planned multisport workout is completed by any activity that day.
/// </summary>
public sealed class ActivityStoredPlanHandler(
    PlanningDbContext db,
    AthleteDays days,
    TimeProvider clock,
    ILogger<ActivityStoredPlanHandler> logger) : IEventHandler<ActivityStored>
{
    public async Task HandleAsync(ActivityStored e, CancellationToken ct)
    {
        if (await db.PlannedWorkouts.AnyAsync(w => w.CompletedActivityId == e.ActivityId, ct))
            return;

        var date = await days.LocalDateAsync(e.UserId, e.StartedAt, ct);
        var candidates = await db.PlannedWorkouts
            .Where(w => w.UserId == e.UserId && w.Date == date && w.Status == WorkoutStatus.Planned
                        && w.Sport != PlannedSports.Rest)
            .OrderBy(w => w.CreatedAt)
            .ToListAsync(ct);

        var match = PlanMatching.Pick(candidates, e.Sport);
        if (match is null)
            return;

        match.Status = WorkoutStatus.Completed;
        match.CompletedActivityId = e.ActivityId;
        match.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Activity {ActivityId} completed planned workout {WorkoutId}", e.ActivityId, match.Id);
    }
}

public static class PlanMatching
{
    /// <summary>Same sport first; otherwise a multisport plan takes any activity. Null if nothing fits.</summary>
    public static PlannedWorkout? Pick(IReadOnlyList<PlannedWorkout> candidates, string activitySport) =>
        candidates.FirstOrDefault(w => w.Sport == activitySport)
        ?? candidates.FirstOrDefault(w => w.Sport == PlannedSports.Multisport);
}